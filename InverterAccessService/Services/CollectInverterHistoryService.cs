using System;
using System.Collections.Generic;
using System.Text;

using InverterAccessService.HistoryLoader;
using InverterAccessService.InverterHistory;
using InverterReading;
using TaranisInterfaces.InverterReadings;

namespace InverterAccessService.Services
{
    internal class CollectInverterHistoryService(AmberPriceService amberPriceService, SettingsService _settingsService, ILogger<QueryInverterService> logger) : BackgroundService
    {
        private readonly LiveMeasuresLoader measureLoader = new LiveMeasuresLoader(_settingsService, logger);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("CollectInverterHistoryService - Starting");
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
                    logger.LogError(e, "CollectInverterHistoryService - Threw Unhandled Exception");
                    exception = e;
                }
                finally
                {
                    if (exception is not null && !stoppingToken.IsCancellationRequested)
                    {
                        logger.LogInformation("CollectInverterHistoryService - Retry after exception in 10 seconds");
                        await Task.Delay(10000, stoppingToken);
                    }
                }
            }
            logger.LogInformation("CollectInverterHistoryService - Stopping");
        }

        public async Task StartProcessingAsync(CancellationToken cancellationToken)
        {
            // ReadAllAsync yields items as they become available in the queue
            await foreach (InverterReading.InverterReading request in QueryInverterService.InverterReadingQueue.RequestChannel.Reader.ReadAllAsync(cancellationToken))
            {
                await ProcessRequestAsync(request);
            }
            await Task.Delay(500); 
        }

        public async Task<ReadingIntervals_Inverter?> GetFiveMinuteReadingsAsync(CancellationToken stoppingToken)
        {
            return await measureLoader.GetFiveMinuteReadingsAsync(stoppingToken);
        }

        private async Task ProcessRequestAsync(InverterReading.InverterReading request)
        {
            TaranisInterfaces.CurrentPriceRecord? price = amberPriceService.GetCurrentPriceRecord();
            measureLoader.LoadCurrentReading(request, price);
        }


    }
}
