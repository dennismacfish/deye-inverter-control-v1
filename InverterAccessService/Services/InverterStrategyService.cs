using InverterAccessService.BuySellStrategies;
using InverterAccessService.Utilities;
using InverterAccessService.InverterHistory;
using Settings;
using TaranisInterfaces;

namespace InverterAccessService.Services
{
    internal class InverterStrategyService : BackgroundService
    {
        public SemaphoreSlim StrategyLock { get; init; } = new(1, 1);
        public EnergySaleInterval[] CurrentSaleIntervals { get; private set; } = Array.Empty<EnergySaleInterval>();
        private ReadingIntervals_SolarForecast? _solarForecast;
        public ReadingIntervals_SolarForecast SolarForecast
        {
            get
            {
                if (_solarForecast is null)
                    throw new Exception("InverterStrategyService.SolarForecast read while null");
                return _solarForecast;
            }
            private set { _solarForecast = value; }
        }

        private ReadingIntervals_LoadEstimate? _loadEstimate;
        public ReadingIntervals_LoadEstimate LoadEstimate
        {
            get
            {
                if (_loadEstimate is null)
                    throw new Exception("InverterAccessService.LoadEstimate read while null");
                return _loadEstimate;
            }
            private set { _loadEstimate = value; }
        }

        private ReadingIntervals_Price? _currentPriceRecords;
        public ReadingIntervals_Price CurrentPriceRecords
        {
            get
            {
                if (_currentPriceRecords is null)
                    throw new Exception("InverterStrategyService.CurrentPriceRecords read while null");
                return _currentPriceRecords;
            }
            private set { _currentPriceRecords = value; }
        }

        private AmberPriceService _amberPriceService;
        private QueryInverterService _queryInverterService;
        private CollectInverterHistoryService _collectInverterHistoryService;

        private SettingsService _settingsService;

        private DateTime? loadedDateEstimates = null;

        private ReadingIntervals_Inverter? _currentReadings = null;

        private ILogger<InverterStrategyService> logger;

        public InverterStrategyService(
            SettingsService settingsService,
            QueryInverterService queryInverterService,
            AmberPriceService amberPriceService,
            CollectInverterHistoryService collectInverterHistoryService,
            ILogger<InverterStrategyService> logger
        )
        {
            _settingsService = settingsService;
            _queryInverterService = queryInverterService;
            _amberPriceService = amberPriceService;
            _collectInverterHistoryService = collectInverterHistoryService;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("InverterStrategyService - Starting");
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
                    logger.LogError(e, "InverterStrategyService - Threw Unhandled Exception");
                    exception = e;
                }
                finally
                {
                    if (exception is not null && !stoppingToken.IsCancellationRequested)
                    {
                        logger.LogInformation("InverterStrategyService - Retry after exception in 10 seconds");
                        await Task.Delay(10000, stoppingToken);
                    }
                }
            }
            logger.LogInformation("InverterStrategyService - Stopping");
        }

        public async Task StartProcessingAsync(CancellationToken stoppingToken)
        {
            DateTime? prevCalcTime = null;
            while (!stoppingToken.IsCancellationRequested)
            {
                bool haveLock = false;
                try
                {
                    await _queryInverterService.EnergyAndPower_Ready.Task;
                    ushort SOC = (ushort)_queryInverterService.EnergyReading.InvSOC;
                    await _amberPriceService.AmberUtilities.ReadingInterval_Price_Ready.Task;

                    // create a shallow copy as we will modify this and do not want to affect other users
                    CurrentPriceRecords = (ReadingIntervals_Price)_amberPriceService.AmberUtilities.CurrentPriceRecords.CreateCopy();
                    if (logger.IsEnabled(LogLevel.Trace))
                        logger.LogTrace("InverterStrategyService.StartProcessingAsync CurrentPriceRecords Date: {date} Interval Count {count}"
                            , CurrentPriceRecords.StartTime.DateTime, CurrentPriceRecords.Intervals.Length);

                    // Align current time to current billing time interval
                    DateTime calcTime = IntervalDateTime.AlignDateTime(
                        DateTime.Now,
                        IntervalType.FiveMinute
                    );

                    // Load current day Solar and Load estimates from history
                    if (loadedDateEstimates == null || loadedDateEstimates.Value.Date != calcTime.Date)
                    {
                        if (loadedDateEstimates is not null)
                        {
                            InverterAccessService.Utilities.VersionInfo.LogProgramVersion(logger);
                            logger.LogInformation("Date Change Detected - From :{dateFrom} To {dateTo}", loadedDateEstimates.Value.Date, calcTime.Date);
                        }
                        logger.LogInformation("Loading Full Day Estimates: {date}", calcTime.Date);

                        (SolarForecast, LoadEstimate) =
                            await ForecastSolarAndLoad.CalcForecastSolarAndLoadAsync(
                                _settingsService.InverterType,
                                calcTime,
                                IntervalType.FiveMinute,
                                10,
                                _settingsService.SettingsAnalysis.AmberApiKey,
                                logger
                            );

                        loadedDateEstimates = calcTime;
                    }

                    ReadingIntervals_SolarForecast solarForecast;
                    bool usedSolarForecastFactor;
                    (usedSolarForecastFactor, solarForecast) = await CalculateSolarForecastFactorAsync(stoppingToken);

                    if (logger.IsEnabled(LogLevel.Trace))
                        if (usedSolarForecastFactor)
                            logger.LogTrace("InverterStrategyService.StartProcessingAsync Factored solarForecast Date: {date} Interval Count {count}"
                                , solarForecast.StartTime.DateTime, solarForecast.Intervals.Length);

                    if (!usedSolarForecastFactor)
                    {
                        logger.LogInformation("InverterStrategyService.StartProcessingAsync - SolarForecastFactor cannot be calculated - waiting for current readings");
                        await Task.Delay(15000, stoppingToken);
                        continue;
                    }

                    // Adjust the Solar, Load and Price estimates such that
                    // the current time interval is the first entry in the arrays
                    ReadingIntervals_Base<ReadingInterval_SolarForecast>.ResetStartTime(
                        solarForecast!,
                        calcTime
                    );
                    ReadingIntervals_Base<ReadingInterval_LoadEstimate>.ResetStartTime(
                        LoadEstimate,
                        calcTime
                    );

                    if (logger.IsEnabled(LogLevel.Trace))
                    {
                        logger.LogTrace("InverterStrategyService.StartProcessingAsync Time Adjusted solarForecast Date: {date} Interval Count {count}"
                            , solarForecast.StartTime.DateTime, solarForecast.Intervals.Length);
                        logger.LogTrace("InverterStrategyService.StartProcessingAsync Time Adjusted loadEstimate Date: {date} Interval Count {count}"
                            , LoadEstimate.StartTime.DateTime, LoadEstimate.Intervals.Length);
                    }

                    // Note For Prices - ResetStartTime overwrites the Intervals array in the shallow copy
                    // - not affecting the original Intervals
                    ReadingIntervals_Base<ReadingInterval_Price>.ResetStartTime(
                        CurrentPriceRecords,
                        calcTime
                    );

                    if (logger.IsEnabled(LogLevel.Trace))
                        logger.LogTrace("InverterStrategyService.StartProcessingAsync Time Adjusted CurrentPriceRecords Date: {date} Interval Count {count}"
                            , CurrentPriceRecords.StartTime.DateTime, CurrentPriceRecords.Intervals.Length);

                    SettingsInverter settingsInverter = _settingsService.SettingsInverterCopy;
                    SettingsAnalysis settingsAnalysis = _settingsService.SettingsAnalysisCopy;

                    // Prepare the structure for estimating battery capacity over the next 24 hours
                    // and for identifying optimal energy buy and sell points
                    BuySellStrategyControl buySellStrategyControl = new BuySellStrategyControl(
                        settingsAnalysis,
                        settingsInverter,
                        solarForecast,
                        LoadEstimate,
                        CurrentPriceRecords,
                        _currentReadings!,
                        (prevCalcTime ?? calcTime) != calcTime,
                        logger
                    );

                    if (stoppingToken.IsCancellationRequested)
                        return;

                    DateTime startTime;
                    EnergySaleInterval[] buySellIntervals;
                    // Perform Buy / Sell analysis over the next 24 hours
                    (startTime, buySellIntervals) = buySellStrategyControl.ExecuteBuyAndSell(SOC);

                    haveLock = await StrategyLock.WaitAsync(20000, stoppingToken);
                    if (!haveLock)
                    {
                        logger.LogInformation("InverterStrategyService.StartProcessingAsync Cannot obtain strategyLock");
                        continue;
                    }

                    // Save the results for use by InverterControlService
                    CurrentSaleIntervals = buySellIntervals;
                    if (buySellIntervals[0].BatteryToGrid_W > 500.0)
                        logger.LogInformation("InverterStrategyService.StartProcessingAsync - Selling: {power}", buySellIntervals[0].BatteryToGrid_W);
                    else if (logger.IsEnabled(LogLevel.Trace))
                        logger.LogTrace("InverterStrategyService.StartProcessingAsync - Not Selling");

                    // Despatch results to connected clients
                    PlanDespatchManager.DespatchCurrentPlan(
                        settingsInverter.Capacity,
                        startTime,
                        buySellIntervals
                    );
                    logger.LogInformation("InverterStrategyService.StartProcessingAsync Chart Data Sent");

                    await Task.Delay(15000, stoppingToken);
                }
                catch (OperationCanceledException e)
                {
                    // Expected when the service is stopped via Ctrl+C; exit gracefully.
                }
                catch (Exception e)
                {
                    logger.LogError(e, "InverterStrategyService.StartProcessingAsync - Threw Unhandled Exception");
                }
                finally
                {
                    if (haveLock)
                        StrategyLock.Release();
                }
            }
        }

        private async Task<(bool, ReadingIntervals_SolarForecast)> CalculateSolarForecastFactorAsync(CancellationToken stoppingToken)
        {
            _currentReadings = await _collectInverterHistoryService.GetFiveMinuteReadingsAsync(stoppingToken);
            if (_currentReadings is null)
            {
                // cancellation requested
                return (false, (ReadingIntervals_SolarForecast)SolarForecast.CreateCopy());
            }

            ReadingIntervals_SolarForecast? solarForecast = (ReadingIntervals_SolarForecast)SolarForecast.CreateCopy();
            
            float currentForecastFactor = 1.0f;

            // Note - no moderation performed across day change - algorithm does not cope with this
            // And solar is effectively zero at this time
            if (DateTime.Now.TimeOfDay <= TimeSpan.FromHours(22.5) && DateTime.Now.TimeOfDay >= TimeSpan.FromHours(1.5))
                currentForecastFactor = ModerateSolarForecast(solarForecast, _currentReadings);
            _queryInverterService.CurrentSolarForecastFactor = currentForecastFactor;
            return (true, solarForecast);
        }      

        // Return value is the last factor applied to forecast based on current solar
        private float ModerateSolarForecast(ReadingIntervals_SolarForecast solarForecast, ReadingIntervals_Inverter currentDayReadings)
        {
            DateTime now = DateTime.Now;
            DateTime sunrise;
            DateTime sunset;
            (sunrise, sunset) = BuySellStrategy_Core.GetNormaliedSunriseSunset(now, _settingsService.SettingsAnalysis.Coordinates);

            int sumIntervals = _settingsService.SettingsInverter.SolarModerationIntervals;
            int thresholdPower = _settingsService.SettingsInverter.SolarModerationThresholdPower;

            DateTime currentStartTime = currentDayReadings.StartTime.DateTime;
            DateTime currentLastIntervalTime = currentDayReadings.Intervals[((int)currentDayReadings.IntervalCount) - 1].StartTime;
            int currentLastIntervalIndex = (int)currentDayReadings.IntervalCount - 1;

            DateTime solarStartTime = solarForecast.StartTime.DateTime.Date + currentStartTime.TimeOfDay;
            int solarStartIndex = solarForecast.CalcIntervalNumber(solarStartTime);
            DateTime solarLastIntervalTime = solarForecast.StartTime.DateTime.Date + currentLastIntervalTime.TimeOfDay;
            int solarLastIntervalIndex = solarForecast.CalcIntervalNumber(solarLastIntervalTime);

            // Note - factor is calculated up to the latest available actuals
            // beyond the most recent time of day, the last calculatd factor is used
            float factor = 1.0f;

            int sumForecast = 0;
            int sumActual = 0;

            for (int i = 0; i <= currentLastIntervalIndex; i++)
            {
                var solar = solarForecast.Intervals[solarStartIndex + i].PVPowerTotal;
                sumForecast += solar;

                // No solar factors apply at night
                // and solar factor calculated from current day is not applied to solar forecast for tomorrow
                DateTime startTime = solarForecast.Intervals[solarStartIndex + i].StartTime;
                if (startTime.TimeOfDay > sunset.TimeOfDay
                || startTime.TimeOfDay < sunrise.TimeOfDay
                || startTime.Date > now.Date)
                {
                    sumActual += solar;
                    continue;
                }

                // Dont include current intervals that are affected by negative price
                // The inverter reduces solar output to just cover load when the price is negative
                // Including these causes excessive solar forecast scaling
                if (currentDayReadings.Intervals[i].SolarLimitedByPrice)
                    sumActual += solar;
                else
                    sumActual += currentDayReadings.Intervals[i].PVPowerTotal;
            }

            if (sumForecast > 0)
                factor = (float)((double)sumActual / (double)sumForecast);
            else
                return factor;

            for (int j = 0; j < solarForecast.Intervals.Length; j++)
            {
                var interval = solarForecast.Intervals[j];

                // The intervals earlier than now will be used to calculate the first part of tomorrow
                // No factor is applied to tomorrow forecasts
                if (interval.StartTime.TimeOfDay <= (now.TimeOfDay - TimeSpan.FromMinutes(5)))
                    continue;

                float val = interval.PV1Power;
                interval.PV1Power = (ushort)(val * factor);
                val = interval.PV2Power;
                interval.PV2Power = (ushort)(val * factor);
                val = interval.PV3Power;
                interval.PV3Power = (ushort)(val * factor);
                val = interval.PV4Power;
                interval.PV4Power = (ushort)(val * factor);

                float limit = _settingsService.SettingsInverter.MaxSolarOutput;
                // Ensure adjusted does not exceed max capable
                if (interval.PVPowerTotal > limit)
                {
                    float reFactor = limit / interval.PVPowerTotal;
                    val = interval.PV1Power;
                    interval.PV1Power = (ushort)(val * reFactor);
                    val = interval.PV2Power;
                    interval.PV2Power = (ushort)(val * reFactor);
                    val = interval.PV3Power;
                    interval.PV3Power = (ushort)(val * reFactor);
                    val = interval.PV4Power;
                    interval.PV4Power = (ushort)(val * reFactor);
                }
            }
            
            return factor;
        }
    }
}
