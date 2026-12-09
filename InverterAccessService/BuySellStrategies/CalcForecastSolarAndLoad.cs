using InverterAccessService.HistoryLoader;
using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using InverterAccessService.InverterHistory;
using Settings;

namespace InverterAccessService.BuySellStrategies
{
    public static class ForecastSolarAndLoad
    {
        public static async Task<(ReadingIntervals_SolarForecast, ReadingIntervals_LoadEstimate)> CalcForecastSolarAndLoadAsync(IInverterType inverterType, DateTime calcTime, IntervalType intervalType, int historyDays, string amberApiKey, ILogger logger)
        {
            HistoryLoader_Energy eLoader = new HistoryLoader_Energy(inverterType, historyDays, amberApiKey, logger);
            ReadingIntervals_Inverter[] inDays = eLoader.LoadRecentDays();
            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("ForecastSolarAndLoad.CalcForecastSolarAndLoadAsync First inDays Date: {date} Interval Count: {count}", inDays[0].StartTime.DateTime, inDays[0].Intervals.Length);
            ReadingIntervals_Inverter[] outDays = ConsolidateInverterDays(inDays, intervalType, logger);
            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("ForecastSolarAndLoad.CalcForecastSolarAndLoadAsync First outDays Date: {date} Interval Count: {count}", outDays[0].StartTime.DateTime, outDays[0].Intervals.Length);
            ReadingIntervals_SolarForecast solarForecast = ReadingsMaximalAndAverage.FindMaximalPVReadings(outDays);
            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("ForecastSolarAndLoad.CalcForecastSolarAndLoadAsync solarForecast Date: {date} Interval Count: {count}", solarForecast.StartTime.DateTime, solarForecast.Intervals.Length);
            ReadingIntervals_LoadEstimate loadEstimate = ReadingsMaximalAndAverage.FindAverageLoadReadings(outDays);
            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("ForecastSolarAndLoad.CalcForecastSolarAndLoadAsync loadEstimate Date: {date} Interval Count: {count}", loadEstimate.StartTime.DateTime, loadEstimate.Intervals.Length);
            return (solarForecast, loadEstimate);
        }

        private static ReadingIntervals_Inverter[] ConsolidateInverterDays(ReadingIntervals_Inverter[] historyDays, IntervalType intervalType, ILogger logger)
        {
            ReadingConsolidation_Inverter consolidator = new ReadingConsolidation_Inverter();
            ReadingIntervals_Inverter[] outDays = new ReadingIntervals_Inverter[historyDays.Length];
            for (int i = 0; i < historyDays.Length; i++)
            {
                outDays[i] = consolidator.ConsolidateReadings(historyDays[i], intervalType);
            }
            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("ForecastSolarAndLoad.ConsolidateInverterDays First outDays Date: {date} Interval Count: {count}", outDays[0].StartTime.DateTime, outDays[0].Intervals.Length);
            return outDays;
        }
    }
}
