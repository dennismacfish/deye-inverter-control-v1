using AmberElectricityAPI.Models;
using InverterAccessService.InverterHistory;
using Settings;
using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace InverterAccessService.BuySellStrategies
{
    public interface ISellStrategy
    {
        public (DateTime, EnergySaleInterval[]) CalculateSellIntervals(float initialBatteryCharge);

    }

    public class BuySellStrategy_Core
    {
        internal EnergyInterval[] Intervals { get; set; }
        internal Settings.SettingsAnalysis SettingsAnalysis { get; set; }
        internal Settings.SettingsInverter SettingsInverter { get; set; }
        internal DateTime StartTime { get; init; }
        internal DateTime Sunrise { get; init; }
        internal DateTime Sunset { get; init; }
        internal int sunriseIndex;

        internal double MaxIntervalBatteryCharge_kWh { get { return this.IntervalEnergyFromPower(SettingsInverter.MaxChargeRate); } }

        internal ILogger logger;
        internal bool startIntervalChanged;

        public BuySellStrategy_Core(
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

        private float GetPrice(float? forecast, float? actual, AdvancedPrice? advancedPrice)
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

    }
}
