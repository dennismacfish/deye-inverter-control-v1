using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
//using CoordinateSharp;
using InverterHistory;
using Settings;
using TaranisInterfaces;

namespace InverterAccessService.AnalysisUtilities
{
    public class AnalysisIntervals
    {
        internal EnergyInterval[] Intervals { get; set; }
        internal Settings.SettingsAnalysis SettingsAnalysis { get; set; }
        internal Settings.SettingsInverter SettingsInverter { get; set; }

        internal double MaxIntervalBatteryCharge_kWh { get { return this.IntervalEnergyFromPower(SettingsInverter.MaxChargeRate);  } }
        internal DateTime StartTime { get; init; }

        public DateTime Sunrise { get; init; }
        public DateTime Sunset { get; init; }

        internal int sunriseIndex;

        private Dictionary<int, IndexRange> currentDictionary = new Dictionary<int, IndexRange>();
        private Dictionary<int, IndexRange>? previousDictionary;
        private bool wasRotated;

        private ILogger logger;

        internal AnalysisIntervals(
            Settings.SettingsAnalysis settingsAnalysis,
            Settings.SettingsInverter settingsBattery,
            ReadingIntervals_SolarForecast readingIntervals_SolarForecast,
            ReadingIntervals_LoadEstimate readingIntervals_LoadEstimate,
            ReadingIntervals_Price readingIntervalsPrice,
            Dictionary<int, IndexRange>? previousDictionary,
            bool startIntervalChanged,
            ILogger logger
        )
        {
            this.logger = logger;
            SettingsAnalysis = settingsAnalysis;
            SettingsInverter = settingsBattery;
            StartTime = readingIntervals_LoadEstimate.StartTime.DateTime;
            this.previousDictionary = previousDictionary;
            this.wasRotated = startIntervalChanged;

            // Calculate Sunrise and Sunset times
            // Expected selling from battery occurs just before Sunrise (morning peak rates)
            // and just after sunset (evening peak rates)
            
            (Sunrise, Sunset) = GetNormaliedSunriseSunset(StartTime, SettingsAnalysis.Coordinates);

            Intervals = new EnergyInterval[settingsAnalysis.IntervalCount];

            for (int i = 0; i < settingsAnalysis.IntervalCount; i++)
            {
                double solarAvailable = readingIntervals_SolarForecast.Intervals[i].PVPowerTotal;

                double load = readingIntervals_LoadEstimate.Intervals[i].LoadAverage_W;
                double energyLoss = readingIntervals_LoadEstimate.Intervals[i].PowerLossAverage_W;
                double buyPrice = (double)(
                    readingIntervalsPrice.Intervals[i].ForecastBuyPrice
                    ?? readingIntervalsPrice.Intervals[i].ActualBuyPrice!
                );
                double sellPrice = (double)(
                    readingIntervalsPrice.Intervals[i].ForecastSellPrice
                    ?? readingIntervalsPrice.Intervals[i].ActualSellPrice!
                );
                Intervals[i] = new EnergyInterval(
                    this,
                    solarAvailable,
                    load,
                    energyLoss,
                    buyPrice,
                    sellPrice,
                    i
                );
            }
        }

        // Calculate power and energy movements in each interval
        //
        internal (DateTime, EnergySaleInterval[], Dictionary<int, IndexRange>) CalculateIntervals(float initialBatteryCharge)
        {
            double prevBattEnergy = initialBatteryCharge; // Initial battery charge in kWh
            for (int i = 0; i < Intervals.Length; i++)
            {
                prevBattEnergy = Intervals[i].AllocateAvailableSolar(prevBattEnergy);
            }

            return (StartTime, CalculateIntervalsWithBatterySell(), currentDictionary);
        }

        private EnergySaleInterval[] CalculateIntervalsWithBatterySell()
        {
            logger.LogTrace("AnalysisIntervals.CalculateIntervalsWithBatterySell Sunrise: {date}"
                , Sunrise);

            sunriseIndex =
                ReadingIntervals_Base<ReadingInterval_Inverter>.CalcIntervalNumberForDateTime(
                    Sunrise < StartTime ? Sunrise.AddDays(1) : Sunrise,
                    StartTime,
                    IntervalType.FiveMinute
                );
            if (sunriseIndex >= Intervals.Length)
            {
                logger.LogError("AnalysisIntervals.CalculateIntervalsWithBatterySell - ***Adjusting sunriseIndex***: StartTime: {StartTime} Sunrise: {Sunrise} sunriseIndex: {sunriseIndex}"
                    ,StartTime, Sunrise, sunriseIndex);

                while (sunriseIndex >= Intervals.Length)
                    sunriseIndex -= Intervals.Length;
            }
            
            logger.LogTrace("AnalysisIntervals.CalculateIntervalsWithBatterySell Sunrise Index: {sunriseIndex}"
                , sunriseIndex);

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
            
            earlyImplementationLists = PriceGroups.BuildPriceIndexRanges(
                candidateEarlySellPoints, currentDictionary
            );
            lateImplementationLists = PriceGroups.BuildPriceIndexRanges(
                candidateLateSellPoints, currentDictionary
            );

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
        
        public static (DateTime sunrise, DateTime sunset) GetNormaliedSunriseSunset(DateTime dateTime, SettingsCoordinates coordinates)
        {
            DateTime sunrise;
            DateTime sunset;

            (sunrise, sunset) = Coordinates.SunriseSunsetDateTimes(coordinates, dateTime);
            while (sunrise.Date < DateTime.Today)
                sunrise = sunrise.AddDays(1);
            while (sunrise.Date > DateTime.Today)
                sunrise = sunrise.AddDays(-1);
            while (sunset.Date < DateTime.Today)
                sunset = sunset.AddDays(1);
            while (sunset.Date > DateTime.Today)
                sunset = sunset.AddDays(-1);

            return (sunrise, sunset);
        }

        public static (DateTime sunrise, DateTime sunset) GetSunriseSunset(SettingsCoordinates coordinates)
        {
            return Coordinates.SunriseSunsetDateTimes(coordinates, DateTime.Now);
        }

        private string FormatForLogKeyInformation(PriceIndexRange indexRange, EnergyInterval[] intervals)
        {
            string str = $"Price: {indexRange.Price}\u00A2 :";
            foreach(var range in indexRange.IndexRanges)
            {
                str += $" [{intervals[range.StartIndex].IntervalTime - DateTime.Today}, {intervals[range.EndIndex].IntervalTime - DateTime.Today + TimeSpan.FromMinutes(5)}]";
            }
            return str;
        }

        public double IntervalEnergyFromPower(double powerWatts)
        {
            // Convert power in watts to energy in kilowatt hours for the interval
            double energyWattMinutes = ((double)powerWatts) * (double)SettingsAnalysis.IntervalDuration;
            double energyWattHours = energyWattMinutes / 60.0;
            double energyKiloWattHours = energyWattHours / 1000.0;
            return Math.Round(energyKiloWattHours, 3);
        }

        public double IntervalPowerFromEnergy(double energyKiloWattHours)
        {
            // convert energy in kilowatt hours to power in watts for the interval
            double energyWattHours = energyKiloWattHours * 1000.0;
            double energyWattMinutes = energyWattHours * 60.0;
            double powerWatts = energyWattMinutes / (double)SettingsAnalysis.IntervalDuration;
            return powerWatts;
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
                if (previousDictionary is not null && indexRange.PricePoints.Count > 1)
                    EvaluatePreviousIndexContributions(indexRange);

                foreach (PricePoint pricePoint in indexRange.PricePoints)
                {
                    double? maxChargeDropAllowed = FindMaxChargeDropAllowed(saleIntervals, pricePoint.Index+1);
                    if (maxChargeDropAllowed is null || maxChargeDropAllowed < 0.0)
                        maxChargeDropAllowed = 0.0;
                    SellOnePriceInterval(saleIntervals, (double)maxChargeDropAllowed, pricePoint);
                }
            }
        }

        private void EvaluatePreviousIndexContributions(IndexRange indexRange)
        {
            IndexRange? previousRange = null;
            int indexIncrease = 0;
            int index = -1;
            if (previousDictionary is not null && indexRange.PricePoints.Count > 1)
            {
                index = indexRange.PricePoints[0].Index;
                // after rotation index numbers were reduced by 1. The entry in the previous dictionary will be 1 higher
                if (wasRotated)
                    indexIncrease = 1;

                previousDictionary.TryGetValue(index + indexIncrease, out previousRange);
            }

            // Check that the intervals in previous match those in current
            if (previousRange is null 
            || previousRange.PricePoints.Count != indexRange.PricePoints.Count)
                return;

            int intervalCount = indexRange.PricePoints.Count;
            int lastIndexSold = -1;
            for(int i = 0; i < intervalCount; i++)
            {
                if (previousRange.PricePoints[i].Index != (indexRange.PricePoints[i].Index + indexIncrease))
                    return;
                if (previousRange.PricePoints[i].ContributionToRange.HasValue)
                    lastIndexSold = i;
            }

            // If it was previously fully sold, copy the previous contribution profile
            if (lastIndexSold + 1 == intervalCount)
            {
                for (int i = 0; i < intervalCount; i++)
                    indexRange.PricePoints[i].ContributionToRange = previousRange.PricePoints[i].ContributionToRange;
                return;
            }

            // reduce the proportions of those sold previously
            for(int i = 0; i <= lastIndexSold; i++)
                indexRange.PricePoints[i].ContributionToRange = (float)(lastIndexSold + 1) / (float)intervalCount;

            int unsoldIntervals = intervalCount - (lastIndexSold + 1);
            // distribute the remains across those that were previously unsold
            int j = 0;
            for (int i = lastIndexSold + 1; i < intervalCount; i++)
                indexRange.PricePoints[i].ContributionToRange =  1.0f / (float)(unsoldIntervals-j);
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

            saleIntervals[pricePoint.Index].SolarToCharge_W += IntervalPowerFromEnergy(solarSell_kWh);
            saleIntervals[pricePoint.Index].BatteryToGrid_W += batterySellPower + solarSellPower;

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

            if (pricePoint.ContributionToRange.HasValue)
            {
                energyChange_kWh *= pricePoint.ContributionToRange.Value;
                double batteryDrop_kWh = batterySell_kWh - energyChange_kWh;
                double batteryDrop_W = IntervalPowerFromEnergy(batteryDrop_kWh);
                saleIntervals[pricePoint.Index].BatteryToGrid_W -= batteryDrop_W;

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

        private void AdjustStartEndCharge(
            EnergySaleInterval[] saleIntervals,
            int startIndex,
            double newStartCharge
        )
        {
            double startCharge = newStartCharge;
            for (int i = startIndex; i < saleIntervals.Length; i++)
            {
                startCharge = saleIntervals[i]
                    .AdjustStartEndCharge(startCharge, SettingsInverter);
            }
        }

        private double? FindMaxChargeDropAllowed(EnergySaleInterval[] saleIntervals, int startIndex)
        {
            int index = startIndex;
            double? maxChargeDropAllowed = null;
            int endIndex;
            if (startIndex < sunriseIndex)
                endIndex = sunriseIndex;
            else
                endIndex = saleIntervals.Length - 1;

            while (index <= endIndex)
            {
                double chargeDropAllowed = saleIntervals[index].BatteryEndCharge_kWh - Intervals[index].MinBatteryCharge_kWh;
                double availableFromSolar_kWh = IntervalEnergyFromPower(Intervals[index].SolarAvailable_W);
                chargeDropAllowed += availableFromSolar_kWh;
                if (maxChargeDropAllowed is null || chargeDropAllowed < maxChargeDropAllowed)
                {
                    maxChargeDropAllowed = chargeDropAllowed;
                }
                /*
                if (startIndex == 1 || startIndex == 2)
                {
                    logger.LogTrace(">>> FindMaxChargeDropAllowed startIndex: {startIndex} index: {index} BatteryEndCharge: {BatteryEndCharge} MinBatteryCharge: {MinBatteryCharge} chargeDropAllowed: {chargeDropAllowed}"
                        , startIndex, index, saleIntervals[index].BatteryEndCharge_kWh, Intervals[index].MinBatteryCharge_kWh, chargeDropAllowed);
                }
                */
                index++;
            }
            return maxChargeDropAllowed;
        }

        // Calculate the minimum charge capacity allowed at this interval
        // based on predicted load and avaiable solar
        internal void CalcMinIntervalBatCharge(
            EnergyInterval[] intervals,
            double minSellCapacity,
            double capacity,
            int sunriseIndex
        )
        {
            logger.LogTrace("AnalysisIntervals.CalcMinIntervalBatCharge intervals Length: {length} sunriseIndex: {sunriseIndex}"
                    , intervals.Length, sunriseIndex);

            // Min energy level is normally near sunrise
            double prevEnergy = minSellCapacity;
            // step back from sunrise adjusting the Min Charge Level
            // by the predicted load and solar in each interval
            for (int i = sunriseIndex; i >= 0; i--)
                prevEnergy = MinIntervalBatCharge(intervals[i], minSellCapacity, capacity, prevEnergy);

            // step back from end of day (next 24h)
            // adjusting the Min Charge Level by the predicted load and solar in each interval
            for (int i = intervals.Length - 1; i > sunriseIndex; i--)
                prevEnergy = MinIntervalBatCharge(intervals[i], minSellCapacity, capacity, prevEnergy);
        }

        // Note - battery energy consumed in the interval is added to MinBatteryCharge
        // to reflect the stored energy required in that interval
        private double MinIntervalBatCharge(
            EnergyInterval interval,
            double minSellCapacity,
            double capacity,
            double prevEnergy
        )
        {
            double batteryDemandEnergy = IntervalEnergyFromPower(interval.TotalLoad_W - interval.InitialSolarAvailable_W);
            prevEnergy = prevEnergy + batteryDemandEnergy;
            if ((prevEnergy) < minSellCapacity)
                interval.MinBatteryCharge_kWh = minSellCapacity;
            else if (prevEnergy > capacity)
                interval.MinBatteryCharge_kWh = capacity;
            else
                interval.MinBatteryCharge_kWh = prevEnergy;
            return interval.MinBatteryCharge_kWh;
        }
    }
}
