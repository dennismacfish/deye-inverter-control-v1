using InverterAccessService.BuySellStrategies;
using InverterHistory;
using Settings;
using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace InverterAccessService.BuySellStrategies
{
    public interface IBuySellStrategy
    {
        public (DateTime, EnergySaleInterval[], Dictionary<int, IndexRange>?) CalculateIntervals(float initialBatteryCharge);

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

            logger.LogTrace("AnalysisIntervals.CalculateIntervalsWithBatterySell Sunrise Index: {sunriseIndex}"
                , sunriseIndex);
        }


        public abstract (DateTime, EnergySaleInterval[], Dictionary<int, IndexRange>?) CalculateIntervals(float initialBatteryCharge);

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

        protected double? FindMaxChargeDropAllowed(EnergySaleInterval[] saleIntervals, int startIndex)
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


    }
}