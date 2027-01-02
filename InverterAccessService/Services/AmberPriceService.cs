using System;
using System.Collections.Generic;
using System.Text;
using AmberAccessUtilities;
using AmberElectricityAPI;
using JsonArchiveManagement;
using InverterAccessService.InverterHistory;
using TaranisInterfaces;


namespace InverterAccessService.Services
{
    public class AmberPriceService(SettingsService settingsService, ILoggerFactory loggerFactory, ILogger<AmberPriceService> logger) : BackgroundService
    {
        //public static AsyncRequestQueue<AmberDayPrices> AmberReadingQueue = new AsyncRequestQueue<AmberDayPrices>();

        private AmberUtilities amberUtilities = null;
        public AmberUtilities AmberUtilities 
        { 
            get
            {
                if (amberUtilities is null)
                {
                    ILogger<AmberUtilities> amberLogger = loggerFactory.CreateLogger<AmberUtilities>();
                    amberUtilities = new AmberUtilities(settingsService.SettingsInverter.AmberApiKey, amberLogger);
                }
                return amberUtilities;
            }
        } 

        private ReadingIntervals_Price? mergedRecords = null;
        private ReadingIntervals_Price MergedRecords
        {
            get 
            {
                if (mergedRecords is null)
                    throw new Exception("MergedRecords is null - must call IsMergedRecordsAvailable first");
                return mergedRecords;
            }
        }
        private CurrentPriceRecord? currentPriceRecord = null;

        public bool IsMergedRecordsAvailable()
        {
            return mergedRecords is not null;
        }

        public ReadingIntervals_Price GetEnergyPriceRecords()
        {
            if (mergedRecords is null)
                throw new Exception("MergedRecords is null - must call IsMergedRecordsAvailable first");
            return mergedRecords;
        }
        public CurrentPriceRecord? GetCurrentPriceRecord()
        {
            return currentPriceRecord;
        }

        private bool isRunning = false;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("AmberPriceService - Starting");
            while (!stoppingToken.IsCancellationRequested)
            {
                Exception? exception = null;
                try
                {
                    await StartProcessingAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // Expected when the service is stopped via Ctrl+C; exit gracefully.
                }
                catch (Exception e)
                {
                    logger.LogError(e, "AmberPriceService - Threw Unhandled Exception");
                    exception = e;
                }
                finally
                {
                    if (exception is not null && !stoppingToken.IsCancellationRequested)
                    {
                        logger.LogInformation("AmberPriceService - Retry after exception in 10 seconds");
                        await Task.Delay(10000, stoppingToken);
                    }
                }
            }
            logger.LogInformation("AmberPriceService - Stopping");
        }

        public async Task StartProcessingAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // After initial startup only query once every price interval (5 minutes)
                    if (isRunning)
                    {
                        //int delay = (int)(GetNextAmberTimeSlot() - DateTime.Now).TotalMilliseconds;
                        //await Task.Delay(delay + 60000, cancellationToken);
                        await Task.Delay(30000, cancellationToken);
                    }
                    else isRunning = true;
                    if (!cancellationToken.IsCancellationRequested)
                        await ProcessRequestAsync(cancellationToken);
                }
                catch (TaskCanceledException)
                {

                }
                catch(Exception e)
                {
                    logger.LogError(e, "AmberPriceService.StartProcessingAsync");
                }
            }
        }

        private async Task ProcessRequestAsync(CancellationToken cancellationToken)
        {
            //if (logger.IsEnabled(LogLevel.Trace))
            //  logger.LogTrace("AmberPriceService.ProcessRequestAsync - Accessing Amber");

            DateTime dateTime = DateTime.Now;
            DateTime date = dateTime.Date;
            ReadingIntervals_Price? records = null;
            try
            {
                records = await AmberUtilities.LoadDayPricesAsync(dateTime);
            }
            catch(Exception e)
            {
                logger.LogError(e, "AmberPriceService.ProcessRequestAsync");
            }
            
            if (records is not null)
            {
                int index = AmberUtilities.GetIntervalForTime(dateTime.TimeOfDay);
                MergePriceRecords(date, records.Intervals, index);
                /*
                var record = new AmberDayPrices(date, MergedRecords.Intervals);
                if (logger.IsEnabled(LogLevel.Trace))
                    logger.LogTrace("AmberPriceService.ProcessRequestAsync - Day Prices Buy: {buy} Sell: {sell}"
                        , record.PriceRecords[index].ActualBuyPrice, record.PriceRecords[index].ActualSellPrice);

                await InverterHub.NotificationController.SendDayPrices(record);
                */
                currentPriceRecord = GetPriceRecord(index);
                if (currentPriceRecord is not null)
                {
                    await InverterHub.NotificationController.SendCurrentPrices(currentPriceRecord);
                    if (logger.IsEnabled(LogLevel.Trace))
                        logger.LogTrace("AmberPriceService.ProcessRequestAsync - Current Price Buy: {buy} Sell: {sell}"
                            , currentPriceRecord.ActualBuyPrice, currentPriceRecord.ActualSellPrice);
                }
                
                SaveCurrentDayPriceRecords(date);
            }
        }

        private CurrentPriceRecord? GetPriceRecord(int index)
        {
            ReadingInterval_Price? curPrice = MergedRecords.Intervals[index];
            if (curPrice is null) return null;
            
            CurrentPriceRecord rec = new CurrentPriceRecord(curPrice.StartTime);
            rec.ActualSellPrice = curPrice.ActualSellPrice;
            rec.ActualBuyPrice = curPrice.ActualBuyPrice;
            return rec;
        }

        private void MergePriceRecords(DateTime date, ReadingInterval_Price[] newRecords, int index)
        {
            if (mergedRecords is null || mergedRecords.StartTime.DateTime.Date != date.Date)
            {
                mergedRecords = ReadingIntervals_Price.GetDayPricesFromZip(date);
                if (mergedRecords is null)
                {
                    mergedRecords = new ReadingIntervals_Price(TaranisInterfaces.IntervalType.FiveMinute, date);
                    MergedRecords.Intervals = newRecords;
                    
                    return;
                }
            }
            for (int i = 0; i < MergedRecords.Intervals.Length; i++)
            {
                if (newRecords[i].ActualBuyPriceRaw.HasValue)
                {
                    if (logger.IsEnabled(LogLevel.Trace))
                        if (MergedRecords.Intervals[i].ActualBuyPriceRaw is not null
                        && (newRecords[i].ActualBuyPriceRaw != MergedRecords.Intervals[i].ActualBuyPriceRaw
                        || newRecords[i].ActualSellPriceRaw != MergedRecords.Intervals[i].ActualSellPriceRaw))
                            logger.LogTrace("AmberPriceService.MergePriceRecords - StartTime: {time} Merged Buy: {buy1} Sell: {sell1} New Buy: {buy2} Sell: {sell2}"
                            , MergedRecords.Intervals[i].StartTime.TimeOfDay
                            , MergedRecords.Intervals[i].ActualBuyPrice, MergedRecords.Intervals[i].ActualSellPrice
                            , newRecords[i].ActualBuyPrice, newRecords[i].ActualSellPrice);

                    //if (MergedRecords.Intervals[i].ActualBuyPriceRaw is null)
                    {
                        // add actual prices when they appear - they should not change as they are "actual"
                        MergedRecords.Intervals[i].ActualBuyPriceRaw = newRecords[i].ActualBuyPriceRaw;
                        MergedRecords.Intervals[i].ActualBuyDescriptor = newRecords[i].ActualBuyDescriptor;
                        MergedRecords.Intervals[i].ActualSellPriceRaw = newRecords[i].ActualSellPriceRaw;
                        MergedRecords.Intervals[i].ActualSellDescriptor = newRecords[i].ActualSellDescriptor;
                        MergedRecords.Intervals[i].ActualBuySpikeStatus = newRecords[i].ActualBuySpikeStatus;
                        MergedRecords.Intervals[i].ActualSellSpikeStatus = newRecords[i].ActualSellSpikeStatus;
                    }
                }
                else if (newRecords[i].ForecastBuyPriceRaw.HasValue)
                {
                    // Update to the most recent forecast if present
                    MergedRecords.Intervals[i].ForecastBuyPriceRaw = newRecords[i].ForecastBuyPriceRaw;
                    MergedRecords.Intervals[i].ForecastBuyDescriptor = newRecords[i].ForecastBuyDescriptor;
                    MergedRecords.Intervals[i].ForecastSellPriceRaw = newRecords[i].ForecastSellPriceRaw;
                    MergedRecords.Intervals[i].ForecastSellDescriptor = newRecords[i].ForecastSellDescriptor;
                    MergedRecords.Intervals[i].ForecastBuySpikeStatus = newRecords[i].ForecastBuySpikeStatus;
                    MergedRecords.Intervals[i].ForecastSellSpikeStatus = newRecords[i].ForecastSellSpikeStatus;
                }
            }
        }

        private void SaveCurrentDayPriceRecords(DateTime date)
        {
            //OneDayPrices oneDayPrices = new OneDayPrices(date.Date, DateTime.Now, mergedRecords.Intervals);
            JsonArchiveManager archiveManager = new JsonArchiveManager("RecentHistory", null, "Day_Prices_" + date.ToString("yyyy-MM-dd"));
            archiveManager.SaveIntoArchive("Amber", null, typeof(ReadingIntervals_Price).Name, MergedRecords, null, FileMode.Create);
        }

        private DateTime GetNextAmberTimeSlot()
        {
            DateTime now = DateTime.Now;
            int timeOfDayInMinutes = (int)now.TimeOfDay.TotalMinutes;
            return now.Date + TimeSpan.FromMinutes(((timeOfDayInMinutes / 5) + 1) * 5);
        }
    }
}
