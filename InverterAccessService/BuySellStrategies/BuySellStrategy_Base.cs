using InverterAccessService.BuySellStrategies;
using Settings;
using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using InverterAccessService.InverterHistory;
using AmberElectricityAPI.Models;

namespace InverterAccessService.BuySellStrategies
{
    public interface IBuySellStrategy
    {
        public (DateTime, EnergySaleInterval[]) CalculateIntervals(float initialBatteryCharge);

    }

    public abstract class BuySellStrategy_Base : IBuySellStrategy
    {
        internal EnergyInterval[] Intervals { get; set; }
        internal Settings.SettingsAnalysis SettingsAnalysis { get; set; }
        internal Settings.SettingsInverter SettingsInverter { get; set; }
        internal DateTime StartTime { get; init; }
        internal DateTime Sunrise { get; init; }
        internal DateTime Sunset { get; init; }
        internal int sunriseIndex;
        internal double MaxIntervalBatteryCharge_kWh { get { return this.IntervalEnergyFromPower(SettingsInverter.MaxChargeRate); } }

        protected ILogger logger;
        protected bool startIntervalChanged;

        public BuySellStrategy_Base(
            Settings.SettingsAnalysis settingsAnalysis,
            Settings.SettingsInverter settingsInverter,
            ReadingIntervals_SolarForecast readingIntervals_SolarForecast,
            ReadingIntervals_LoadEstimate readingIntervals_LoadEstimate,
            ReadingIntervals_Price readingIntervalsPrice,
            ReadingIntervals_Inverter currentReadings,
            bool startIntervalChanged,
            ILogger logger)
        {
            SettingsAnalysis = settingsAnalysis;
            SettingsInverter = settingsInverter;
            this.logger = logger;
            this.startIntervalChanged = startIntervalChanged;

            StartTime = readingIntervals_LoadEstimate.StartTime.DateTime;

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
                double buyPrice = (double)GetPrice(
                    readingIntervalsPrice.Intervals[i].ForecastBuyPrice,
                    readingIntervalsPrice.Intervals[i].ActualBuyPrice,
                    readingIntervalsPrice.Intervals[i].AdvancedBuyPrice);
                double sellPrice = (double)GetPrice(
                    readingIntervalsPrice.Intervals[i].ForecastSellPrice, 
                    readingIntervalsPrice.Intervals[i].ActualSellPrice,
                    readingIntervalsPrice.Intervals[i].AdvancedSellPrice);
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

            sunriseIndex =
                ReadingIntervals_Base<ReadingInterval_Inverter>.CalcIntervalNumberForDateTime(
                    Sunrise < StartTime ? Sunrise.AddDays(1) : Sunrise,
                    StartTime,
                    IntervalType.FiveMinute
                );
            if (sunriseIndex >= Intervals.Length)
            {
                logger.LogError("AnalysisIntervals.CalculateIntervalsWithBatterySell - ***Adjusting sunriseIndex***: StartTime: {StartTime} Sunrise: {Sunrise} sunriseIndex: {sunriseIndex}"
                    , StartTime, Sunrise, sunriseIndex);

                while (sunriseIndex >= Intervals.Length)
                    sunriseIndex -= Intervals.Length;
            }

            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("AnalysisIntervals.CalculateIntervalsWithBatterySell Sunrise Index: {sunriseIndex}"
                    , sunriseIndex);
        }

        private float GetPrice(float? forecast, float? actual, AdvancedPrice? advancedPrice )
        {
            if (actual is not null)
                return actual.Value;
            if (advancedPrice is not null)
                if (SettingsInverter.AdvancedPriceType == AdvancedPriceType.Predicted)
                    return advancedPrice.Predicted;
                else if (SettingsInverter.AdvancedPriceType == AdvancedPriceType.High)
                    return advancedPrice.High;
                else 
                    return advancedPrice.Low;
            return forecast!.Value;
        }

        public abstract (DateTime, EnergySaleInterval[]) CalculateIntervals(float initialBatteryCharge);

        protected void AdjustStartEndCharge(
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

        protected string FormatForLogKeyInformation(PriceIndexRange indexRange, EnergyInterval[] intervals)
        {
            string str = $"Price: {indexRange.Price}\u00A2 :";
            foreach (var range in indexRange.IndexRanges)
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

        // Find the charge drop allowed on intervals beyond this interval
        // Reducing the charge at the start interval is limited by the impact on following intervals
        // If the start interval is before sunrise, Scan forward from the specified interval until sunrise 
        // If the start interval is after sunrise, scan forward to the end interval
        protected (double chargeDrop, bool reduceBatCharge) FindMaxChargeDropAllowed(EnergySaleInterval[] saleIntervals, IndexRange indexRange)
        {
            int index = indexRange.EndIndex + 1;
            int? lastIntervalAtFullCharge = FindLastIntervalAtFulCharge(saleIntervals, index);
            //double chargeDropRequested_kWh = FindChargeDropRequested(saleIntervals, indexRange);
            double recoveredFromAvailable_kWh = 0.0;
            
   
            double maxChargeDropAllowed = double.MaxValue;
            int endIndex;
            if ((indexRange.EndIndex + 1) < sunriseIndex)
                endIndex = sunriseIndex;
            else
                endIndex = saleIntervals.Length - 1;

            while (index <= endIndex)
            {
                bool intervalAtFullCharge = saleIntervals[index].BatteryEndCharge_kWh >= SettingsInverter.Capacity;
                double availableFromSolar_kWh = IntervalEnergyFromPower(Intervals[index].SolarAvailable_W);
                if (intervalAtFullCharge)
                {
                    recoveredFromAvailable_kWh += availableFromSolar_kWh;
                }
                if (lastIntervalAtFullCharge.HasValue && indexRange.EndIndex < lastIntervalAtFullCharge.Value)
                    return (recoveredFromAvailable_kWh, true);

                double chargeDropAllowed = saleIntervals[index].BatteryEndCharge_kWh - Intervals[index].MinBatteryCharge_kWh;
                
                // Note that available solar can absorb a drop on following intervals
                //chargeDropAllowed += availableFromSolar_kWh;
                if (chargeDropAllowed < maxChargeDropAllowed)
                {
                    maxChargeDropAllowed = chargeDropAllowed;
                }
                index++;
            }
            return (maxChargeDropAllowed, false);
        }

        protected double FindChargeDropRequested(EnergySaleInterval[] saleIntervals, IndexRange indexRange)
        {
            double chargePowerDropRequested = double.MaxValue;

            for(int i = indexRange.StartIndex; i <= indexRange.EndIndex; i++)
            {
                double solarToCharge = saleIntervals[i].SolarToCharge_W;
                //double solarAvailable = saleIntervals[i].SolarAvailable_W;
                //double solarToGrid = saleIntervals[i].SolarToGrid_W;

                if (solarToCharge < chargePowerDropRequested)
                    chargePowerDropRequested = solarToCharge;
            }
            return IntervalEnergyFromPower(chargePowerDropRequested) * indexRange.PricePoints.Count;
        }

        protected int? FindLastIntervalAtFulCharge(EnergySaleInterval[] saleIntervals, int startIndex)
        {
            int? lastInterval = null;
            for(int i = startIndex; i < saleIntervals.Length; i++)
            {
                if (i > sunriseIndex)
                    break;
                if (saleIntervals[i].BatteryEndCharge_kWh >= SettingsInverter.Capacity)
                    lastInterval = i;
            }
            return lastInterval;
        }

        // Scan all EnergyIntervals and calculate the minimum allowable battry charge in each interval
        // Selling operations on any interval are not allowed to cause any of the subsequent intervals to drop
        // below the limit calculated for that interval
        internal void CalcMinIntervalBatCharge(
            EnergyInterval[] intervals,
            double minSellCapacity,
            double capacity,
            int sunriseIndex
        )
        {
            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("AnalysisIntervals.CalcMinIntervalBatCharge intervals Length: {length} sunriseIndex: {sunriseIndex}"
                    , intervals.Length, sunriseIndex);

            // Min energy level is normally near sunrise
            // Start with min set to the specified minimum at sunrise and calculate backwards to midnight
            // then from midnight tomorrow back to sunrise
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

            // Note prevEnergy will reduce if there is solar available in excess of load
            // It will increase when load exceeds available solar
            // Enforce that prevEnergy cannot drop below the set minimum battery charge
            if ((prevEnergy) < minSellCapacity)
                interval.MinBatteryCharge_kWh = minSellCapacity;
            // also ensure prevEnergy does not exceed battery capacity
            else if (prevEnergy > capacity)
                interval.MinBatteryCharge_kWh = capacity;
            else
                interval.MinBatteryCharge_kWh = prevEnergy;
            return interval.MinBatteryCharge_kWh;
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

        // Enforce specified max export rate and not sell to below hard minimum bat charge
        // Applies allowed drop to grid export and returns the allowed extra sell power
        protected double ApplyBatterySell(EnergySaleInterval interval, double batSellRequested_kWh)
        {
            // Absolute max allowed
            double batSellAvailable_kWh = interval.BatteryEndCharge_kWh - interval.MinBatteryCharge_kWh;
            if (batSellAvailable_kWh <= 0.0)
                return 0.0;

            if (batSellRequested_kWh < batSellAvailable_kWh)
                batSellAvailable_kWh = batSellRequested_kWh;

            double exportPower_W = interval.BatteryToGrid_W + IntervalPowerFromEnergy(batSellAvailable_kWh);
            if (exportPower_W > SettingsInverter.MaxChargeRate)
                exportPower_W = SettingsInverter.MaxChargeRate;

            interval.BatteryToGrid_W = exportPower_W;
            return exportPower_W;
        }
    }
}