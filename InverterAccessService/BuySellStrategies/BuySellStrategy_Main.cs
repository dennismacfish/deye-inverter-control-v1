
using Settings;
using TaranisInterfaces;
using InverterAccessService.InverterHistory;

namespace InverterAccessService.BuySellStrategies
{
    public class BuySellStrategy_Main : BuySellStrategy_Base, IBuySellStrategy
    {

        internal BuySellStrategy_Main(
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
                // Result is each EnergyInterval has an estimated battery capacity
                // and an amount of surplus solar (if any)
                prevBattEnergy = Intervals[i].AllocateAvailableSolar(prevBattEnergy);
            }

            // Scan all EnergyIntervals and calculate the minimum allowable battry charge in each interval
            // Selling operations on any interval are not allowed to cause any of the subsequent intervals to drop
            // below the limit calculated for that interval
            CalcMinIntervalBatCharge(Intervals, SettingsInverter.MinSellCapacity, SettingsInverter.Capacity, sunriseIndex);

            // Calculate the optimal selling intervals based upon forecast prices
            return (StartTime, CalculateIntervalsWithBatterySell());
        }

        // Calculate the optimal selling intervals based upon forecast prices
        private EnergySaleInterval[] CalculateIntervalsWithBatterySell()
        {
            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("AnalysisIntervals.CalculateIntervalsWithBatterySell Sunrise: {date}"
                    , Sunrise);

            // Build a list of all intervals that qualify for selling based upon forecast sell price
            // List is sorted descending by NormalizedPrice then Ascending by index within NormalizedPrice
            List<PricePoint> candidateSellPoints = PriceGroups.GetSortedSellPricePoints(SettingsInverter.MinSellPrice, Intervals);

            // Build a list of selling intervals that occur before the next sunrise
            List<PricePoint> candidateEarlySellPoints = new List<PricePoint>();
            foreach (var point in candidateSellPoints)
                if (point.Index <= sunriseIndex)
                    candidateEarlySellPoints.Add(point);

            // Build a list of selling intervals that occur after the next sunrise
            List<PricePoint> candidateLateSellPoints = new List<PricePoint>();
            foreach (var point in candidateSellPoints)
                if (point.Index > sunriseIndex)
                    candidateLateSellPoints.Add(point);

            List<PriceIndexRange> earlyImplementationLists;
            List<PriceIndexRange> lateImplementationLists;

            // Build a list of selling interval ranges where each range contains contiguous intervals
            // Intervals are included in a range if their prices are within a certain tolerance of each other
             
            // Separate range lists for before and after sunrise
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
            // Evaluate before sunrise first
            // Selling will not drop battery charge below the minimum at sunrise
            EvaluateForExport(saleIntervals, earlyImplementationLists);
            // Then evaluate after sunrise, sales after sunrise cannot impact intervals before sunrise
            EvaluateForExport(saleIntervals, lateImplementationLists);

            return saleIntervals;
        }

        private void EvaluateForExport(EnergySaleInterval[] saleIntervals,
                List<PriceIndexRange> implementationLists
        )
        {
            int index = 0;

            // Scan selling points from highest price to lowest
            // schedule selling of highest prices first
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
            // The increments reduce the number of modbus writes required to maintain an appropriate selling power
            double minIntervalChargeDrop = IntervalEnergyFromPower(SettingsInverter.SellingStepPower);
            foreach (IndexRange indexRange in range.IndexRanges)
            {
                // Find the charge allowed on intervals beyond this interval
                double maxChargeDropAllowed;
                bool reduceBatCharge;
                (maxChargeDropAllowed, reduceBatCharge) = FindMaxChargeDropAllowed(saleIntervals, indexRange);
                if (maxChargeDropAllowed < 0.0)
                    maxChargeDropAllowed = 0.0;
                // distribute the allowed drop across all intervals in the current index range
                double adjustedMaxChargeDropAllowed =  maxChargeDropAllowed / indexRange.PricePoints.Count;
                int count = indexRange.PricePoints.Count;
                while (adjustedMaxChargeDropAllowed < minIntervalChargeDrop)
                {
                    if (--count == 0)
                    {
                        adjustedMaxChargeDropAllowed = 0.0;
                        break;
                    }
                    adjustedMaxChargeDropAllowed = maxChargeDropAllowed / count;
                }

                for(int i = 0; i < count; i++)
                {
                    // Sell each interval in the range limited to the allowed battery charge drop
                    SellOnePriceInterval(saleIntervals, (double)maxChargeDropAllowed, indexRange.PricePoints[i], reduceBatCharge);
                }
            }
        }

        private void SellOnePriceInterval(EnergySaleInterval[] saleIntervals, double maxChargeDropAllowed_kWh, PricePoint pricePoint, bool reduceBatCharge)
        {
            // max allowed export energy for a single interval
            double maxGridIntervalExport_kWh = IntervalEnergyFromPower( SettingsInverter.MaxGridExport);

            EnergySaleInterval interval = saleIntervals[pricePoint.Index];

            if (reduceBatCharge)
            {
                double solarCharge_kWh = IntervalEnergyFromPower(interval.SolarToCharge_W);
                double solarChargeDrop_kWh;
                if (solarCharge_kWh > maxChargeDropAllowed_kWh)
                    solarChargeDrop_kWh = maxChargeDropAllowed_kWh;
                else
                    solarChargeDrop_kWh = solarCharge_kWh;
                interval.BatteryToGrid_W += IntervalPowerFromEnergy(solarChargeDrop_kWh);
            }

            interval.Sold = true;
            double batteryCharge_kWh = interval.BatteryEndCharge_kWh;
            double minBatteryCharge_kWh = interval.MinBatteryCharge_kWh;
            double solarAvailableForSale_kWh = IntervalEnergyFromPower(interval.SolarAvailableForSale_W);

            // allowed max energy drop in this interval
            double batteryAvailable_kWh = batteryCharge_kWh - minBatteryCharge_kWh;
            if (batteryAvailable_kWh < 0.0)
                batteryAvailable_kWh = 0.0;
            double batteryAvailable_W = IntervalPowerFromEnergy(batteryAvailable_kWh);

            // Add in the available solar for save
            double availableForSale_kWh = solarAvailableForSale_kWh + batteryAvailable_kWh;

            double energyRequired_kWh;
            double energyToSell_kWh;
            double solarSell_kWh;
            double batterySell_kWh;

            if (availableForSale_kWh <= 0.0)
                return;
            else
            {
                energyRequired_kWh = availableForSale_kWh;

                // calc energy to sell limited by interval max export limit
                if (energyRequired_kWh > maxGridIntervalExport_kWh)
                    energyToSell_kWh = maxGridIntervalExport_kWh;
                else
                    energyToSell_kWh = energyRequired_kWh;

                // Allocate solar first then battery
                if (solarAvailableForSale_kWh >= energyToSell_kWh)
                {
                    solarSell_kWh = energyToSell_kWh;
                    batterySell_kWh = 0.0;
                }
                else
                {
                    solarSell_kWh = solarAvailableForSale_kWh;
                    batterySell_kWh = energyToSell_kWh - solarAvailableForSale_kWh;
                }

                if (batterySell_kWh > batteryAvailable_kWh)
                    batterySell_kWh = batteryAvailable_kWh;
            }

            var batterySellPower = IntervalPowerFromEnergy(batterySell_kWh);
            var solarSellPower = IntervalPowerFromEnergy(solarSell_kWh);
            // Deye inverters do not export from battery at less than 500 watts
            // TOU settings power restriction
            if (batterySellPower < 1000.0)
            {
                return;
            }

            //interval.SolarToGrid_W += IntervalPowerFromEnergy(solarSell_kWh);
            interval.BatteryToGrid_W += batterySellPower;

            double energyChange_kWh = batterySell_kWh;

            // Ensure battery charge drop is within limits set by future intervals
            if (energyChange_kWh > maxChargeDropAllowed_kWh)
            {
                var batteryDelta_kWh = energyChange_kWh - (double)maxChargeDropAllowed_kWh;
                interval.BatteryToGrid_W -= IntervalPowerFromEnergy(batteryDelta_kWh);
                batterySell_kWh -= batteryDelta_kWh;
                if (batterySell_kWh < 0.0)
                {
                    batterySell_kWh = 0.0;
                }
                energyChange_kWh = batterySell_kWh;
            }

            AdjustStartEndCharge(
                saleIntervals,
                pricePoint.Index + 1,
                interval.BatteryEndCharge_kWh
            );
        }
    }
}
