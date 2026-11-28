using System;
using System.Collections.Generic;
using System.Text;
using AmberElectricityAPI;
using DeyeAPI;
using DeyeEnergyUtilities;
using JsonArchiveManagement;
using TaranisInterfaces;
using InverterHistory;
using AmberAccessUtilities;

namespace InverterAccessService.HistoryLoader
{
    public class HistoryLoader_Price : HistoryLoaderBase<ReadingIntervals_Price>
    {
        public static readonly int AmberResolution = 5;
        private AmberAccessUtilities.AmberUtilities amberUtilities;
        

        public HistoryLoader_Price(string apiKey, ILogger logger ) : base(1, IntervalType.FiveMinute, logger)
        {
            amberUtilities = new AmberUtilities(apiKey, logger);
        }

        protected override ReadingIntervals_Price? LoadOneDayFromZip(DateTime date)
        {
            ReadingIntervals_Price? dayReadings = ReadingIntervals_Price.GetDayPricesFromZip(date.Date);

            if (dayReadings is not null)
                logger.LogTrace("HistoryLoader_Price.LoadOneDayFromZip Loaded Date: {date}", dayReadings.StartTime.DateTime);
            else
                logger.LogTrace("HistoryLoader_Price.LoadOneDayFromZip Not Found for Date: {date}", date);

            return dayReadings;
        }

        protected override ReadingIntervals_Price? LoadOneDayFromSource(DateTime date, bool autoSave = true)
        {
            ReadingIntervals_Price? rec = Task.Run(() => amberUtilities.LoadDayPricesAsync(date.Date)).GetAwaiter().GetResult();
            if (rec is not null)
                logger.LogTrace("HistoryLoader_Price.LoadOneDayFromSource Loaded Date: {date}", rec.StartTime.DateTime);
            else
                logger.LogTrace("HistoryLoader_Price.LoadOneDayFromSource Not Found for Date: {date}", date);
            return rec;
        }

        public async Task<ReadingIntervals_Price?> GetCurrentEnergyPriceRecordAsync(CancellationToken cancellationToken)
        {
            /*
            await EnergyPriceRecords_Ready.Task;
            if (cancellationToken.IsCancellationRequested)
                return null;
            if (CurrentPriceRecords is null)
                return null;
            for (int i = 0; i < CurrentPriceRecords.Length; i++)
                if (CurrentPriceRecords[i] is null)
                    return null;
                else if (CurrentPriceRecords[i].IsCurrentPrice)
                    return CurrentPriceRecords[i];
            */
            return null;
        }
    }
}
