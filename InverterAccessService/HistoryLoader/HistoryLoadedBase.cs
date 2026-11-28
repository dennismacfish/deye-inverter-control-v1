using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace InverterAccessService.HistoryLoader
{
    public abstract class HistoryLoaderBase<TMeasurement> where TMeasurement : class
    {
        protected IntervalType intervalType;
        protected int historyDays;
        protected ILogger logger;

        internal HistoryLoaderBase(int historyDays, IntervalType intervalType, ILogger logger)
        {
            this.logger = logger;
            this.historyDays = historyDays;
            this.intervalType = intervalType;
        }

        public TMeasurement[] LoadRecentDays()
        {
            TMeasurement[] readingDays = new TMeasurement[historyDays];
            for (int i = 0; i < historyDays; i++)
            {
                readingDays[i] = LoadOneDay(DateTime.Today.AddDays(-(i + 1)));
            }

            return readingDays;
        }

        public TMeasurement LoadOneDay(DateTime date, bool autoSave = true, bool alwaysLoadFromSource = false)
        {
            TMeasurement? dayReadings = null;
            if (!alwaysLoadFromSource)
                dayReadings = LoadOneDayFromZip(date);
            
            if (dayReadings is null)
            {
                dayReadings = LoadOneDayFromSource(date, autoSave);
            }
            return dayReadings;
        }

        protected abstract TMeasurement? LoadOneDayFromZip(DateTime date);

        protected abstract TMeasurement? LoadOneDayFromSource(DateTime date, bool autoSave = true);

    }
}
