
using Settings;
using TaranisInterfaces;
using InverterAccessService.InverterHistory;

namespace InverterAccessService.BuySellStrategies
{
    public class BuySellStrategy_New : BuySellStrategy_Base, IBuySellStrategy
    {

        internal BuySellStrategy_New(
            Settings.SettingsAnalysis settingsAnalysis,
            Settings.SettingsInverter settingsInverter,
            ReadingIntervals_SolarForecast readingIntervals_SolarForecast,
            ReadingIntervals_LoadEstimate readingIntervals_LoadEstimate,
            ReadingIntervals_Price readingIntervalsPrice,
            ReadingIntervals_Inverter currentReadings,
            bool startIntervalChanged,
            ILogger logger
        ) : base(settingsAnalysis, settingsInverter, readingIntervals_SolarForecast, readingIntervals_LoadEstimate, readingIntervalsPrice, currentReadings, startIntervalChanged, logger)
        {

        }

        // Calculate power and energy movements in each interval
        //
        public override (DateTime, EnergySaleInterval[]) CalculateIntervals(float initialBatteryCharge)
        {
            double prevBattEnergy = initialBatteryCharge; // Initial battery charge in kWh
            for (int i = 0; i < Intervals.Length; i++)
            {
                // Allocate available solar to load and to charge battery when battery is below max capacity.
                // Result is each interval has an estimated battery capacity
                // and an amount of surplus solar (if any)
                prevBattEnergy = Intervals[i].AllocateAvailableSolar(prevBattEnergy);
            }

            return (StartTime, CalculateIntervalsWithBatterySell());
        }

        private EnergySaleInterval[] CalculateIntervalsWithBatterySell()
        {
            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("AnalysisIntervals.CalculateIntervalsWithBatterySell Sunrise: {date}"
                    , Sunrise);

            CalcMinIntervalBatCharge(Intervals, SettingsInverter.MinSellCapacity, SettingsInverter.Capacity, sunriseIndex);

            // List is sorted descending by NormalizedPrice then Ascending by index within NormalizedPrice
            List<PricePoint> candidateSellPoints = PriceGroups.GetSortedSellPricePoints(SettingsInverter.MinSellPrice, Intervals);

            List<PricePoint> candidateEarlySellPoints = new List<PricePoint>();
            foreach (var point in candidateSellPoints)
                if (point.Index <= sunriseIndex)
                    candidateEarlySellPoints.Add(point);

            List<PricePoint> candidateLateSellPoints = new List<PricePoint>();
            foreach (var point in candidateSellPoints)
                if (point.Index > sunriseIndex)
                    candidateLateSellPoints.Add(point);

            List<PriceIndexRange> earlyImplementationLists;
            List<PriceIndexRange> lateImplementationLists;

            earlyImplementationLists = PriceGroups.BuildPriceIndexRanges(candidateEarlySellPoints);
            lateImplementationLists = PriceGroups.BuildPriceIndexRanges(candidateLateSellPoints);

            if (logger.IsEnabled(LogLevel.Trace))
            {
                logger.LogTrace("AnalysisIntervals Early Sell Points");
                foreach (var range in earlyImplementationLists)
                    logger.LogTrace("Early Ranges: {range}", FormatForLogKeyInformation(range, Intervals));

                logger.LogTrace("AnalysisIntervals Late Sell Points");
                foreach (var range in lateImplementationLists)
                    logger.LogTrace("Late Ranges: {range}", FormatForLogKeyInformation(range, Intervals));
            }

            return EvaluateForExport(earlyImplementationLists, lateImplementationLists);
        }

        private EnergySaleInterval[] EvaluateForExport(
            List<PriceIndexRange> earlyImplementationLists,
            List<PriceIndexRange> lateImplementationLists
        )
        {
            EnergySaleInterval[] saleIntervals = PrepareSaleIntervals();
            EvaluateForExport(saleIntervals, earlyImplementationLists);
            EvaluateForExport(saleIntervals, lateImplementationLists);

            return saleIntervals;
        }

        private void EvaluateForExport(EnergySaleInterval[] saleIntervals,
                List<PriceIndexRange> implementationLists
        )
        {
            int index = 0;

            while (index < implementationLists.Count)
            {
                SellOnePrice(
                    saleIntervals,
                    implementationLists[index]
                );
                index++;
            }
        }

        private EnergySaleInterval[] PrepareSaleIntervals()
        {
            EnergySaleInterval[] saleIntervals = new EnergySaleInterval[
                SettingsAnalysis.IntervalCount
            ];
            for (int i = 0; i < SettingsAnalysis.IntervalCount; i++)
                saleIntervals[i] = new EnergySaleInterval(Intervals[i]);
            return saleIntervals;
        }

        private void SellOnePrice(EnergySaleInterval[] saleIntervals, PriceIndexRange range)
        {
            foreach (IndexRange indexRange in range.IndexRanges)
            {
                double? maxChargeDropAllowed = FindMaxChargeDropAllowed(saleIntervals, indexRange.PricePoints.Last().Index + 1);
                if (maxChargeDropAllowed is null || maxChargeDropAllowed < 0.0)
                    maxChargeDropAllowed = 0.0;
                maxChargeDropAllowed /= indexRange.PricePoints.Count;

                foreach (PricePoint pricePoint in indexRange.PricePoints)
                {
                    SellOnePriceInterval(saleIntervals, (double)maxChargeDropAllowed, pricePoint);
                }
            }
        }

        private void SellOnePriceInterval(EnergySaleInterval[] saleIntervals, double maxChargeDropAllowed_kWh, PricePoint pricePoint)
        {
            double maxGridIntervalExport_kWh = IntervalEnergyFromPower(
                SettingsInverter.MaxGridExport
            );

            double batteryCharge_kWh = saleIntervals[pricePoint.Index].BatteryEndCharge_kWh;
            double minBatteryCharge_kWh = saleIntervals[pricePoint.Index].MinBatteryCharge_kWh;
            double solarAvailable_kWh = IntervalEnergyFromPower(saleIntervals[pricePoint.Index].SolarAvailable_W);

            double batteryAvailable_kWh = batteryCharge_kWh - minBatteryCharge_kWh;
            if (batteryAvailable_kWh < 0.0)
                batteryAvailable_kWh = 0.0;
            double batteryAvailable_W = IntervalPowerFromEnergy(batteryAvailable_kWh);

            double availableForSale_kWh = solarAvailable_kWh + batteryAvailable_kWh;

            double energyRequired_kWh;
            double energyToSell_kWh;
            double solarSell_kWh;
            double batterySell_kWh;

            if (availableForSale_kWh <= 0.0)
                return;
            else
            {
                energyRequired_kWh = availableForSale_kWh;

                if (energyRequired_kWh > maxGridIntervalExport_kWh)
                    energyToSell_kWh = maxGridIntervalExport_kWh;
                else
                    energyToSell_kWh = energyRequired_kWh;

                if (solarAvailable_kWh >= energyToSell_kWh)
                {
                    solarSell_kWh = energyToSell_kWh;
                    batterySell_kWh = 0.0;
                }
                else
                {
                    solarSell_kWh = solarAvailable_kWh;
                    batterySell_kWh = energyToSell_kWh - solarAvailable_kWh;
                }

                if (batterySell_kWh > batteryAvailable_kWh)
                    batterySell_kWh = batteryAvailable_kWh;
            }

            var batterySellPower = IntervalPowerFromEnergy(batterySell_kWh);
            var solarSellPower = IntervalPowerFromEnergy(solarSell_kWh);
            // Deye inverters do not export from battery at less than 500 watts
            // TOU settings power restriction
            if (batterySellPower < 500.0)
            {
                saleIntervals[pricePoint.Index].SolarToGrid_W = solarSellPower;
                return;
            }

            saleIntervals[pricePoint.Index].SolarToGrid_W += IntervalPowerFromEnergy(solarSell_kWh);
            saleIntervals[pricePoint.Index].BatteryToGrid_W += batterySellPower;

            double energyChange_kWh = batterySell_kWh;

            if (energyChange_kWh > maxChargeDropAllowed_kWh)
            {
                var batteryDelta_kWh = energyChange_kWh - (double)maxChargeDropAllowed_kWh;
                saleIntervals[pricePoint.Index].BatteryToGrid_W -= IntervalPowerFromEnergy(batteryDelta_kWh);
                batterySell_kWh -= batteryDelta_kWh;
                if (batterySell_kWh < 0.0)
                {
                    batterySell_kWh = 0.0;
                }
                energyChange_kWh = batterySell_kWh;
            }

            if (energyChange_kWh <= 0.0)
                // no battery energy sold, so no contribution to range
                pricePoint.ContributionToRange = null;
            else if (pricePoint.ContributionToRange.HasValue)
            {
                energyChange_kWh *= pricePoint.ContributionToRange.Value;
                double batteryDrop_kWh = batterySell_kWh - energyChange_kWh;
                double batteryDrop_W = IntervalPowerFromEnergy(batteryDrop_kWh);
                saleIntervals[pricePoint.Index].BatteryToGrid_W -= batteryDrop_W;

                if (logger.IsEnabled(LogLevel.Trace))
                    logger.LogTrace("SellOnePriceInterval.SellOnePriceInterval index: {index} Time: {time} batterySell_kWh: {batterySell_kWh} adjustedSell: {adjustedSell}"
                        , pricePoint.Index, saleIntervals[pricePoint.Index].StartTime, batterySell_kWh, energyChange_kWh);
            }
            else
                pricePoint.ContributionToRange = 1.0f;

            AdjustStartEndCharge(
                saleIntervals,
                pricePoint.Index + 1,
                saleIntervals[pricePoint.Index].BatteryEndCharge_kWh
            );
        }
    }
}
