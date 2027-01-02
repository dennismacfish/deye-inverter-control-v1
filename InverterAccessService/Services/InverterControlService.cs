using InverterAccessService.BuySellStrategies;
using Settings;
using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace InverterAccessService.Services
{
    internal class InverterControlService(
        InverterStrategyService strategyService,
        QueryInverterService queryInverterService,
        AmberPriceService amberPriceService,
        SettingsService settingsService,
        ILogger<InverterControlService> logger
        ) : BackgroundService
    {

        // Solar Sell currently enabled
        // Initial state detected at startup - records initial manual state
        private bool _energySellOn = true;

        private float _minFeedInTarrif = 0.001f; // Default - Allow feed-in for any price above zero

        private SettingsTimeOfUse_Modbus? _currentTouSettings;

        private int _currentPeriodIndex;
        private bool? autoBuy = null;
        private bool? autoSell = null;

        private bool UseBuyOrSell {  get { return (autoBuy ?? false) || (autoSell ?? false); } }

        private CurrentPriceRecord? currentPrices;

        private BuySellActivity currentBuySellActivity = new BuySellActivity(BuySellType.NoActivity);

        public BuySellActivity CurrentBuySellActivity
        {
            get { return currentBuySellActivity; }
            set
            {
                currentBuySellActivity = value;
                Services.InverterHub.NotificationController.SendCurrentActivity(currentBuySellActivity).GetAwaiter().GetResult();
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("InverterControlService - Starting");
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
                    logger.LogError(e, "InverterControlService - Threw Unhandled Exception");
                    exception = e;
                }
                finally
                {
                    if (exception is not null && !stoppingToken.IsCancellationRequested)
                    {
                        logger.LogInformation("InverterControlService - Retry after exception in 10 seconds");
                        await Task.Delay(10000, stoppingToken);
                    }
                }
            }
            logger.LogInformation("InverterControlService - Stopping");
        }

        private async Task StartProcessingAsync(CancellationToken stoppingToken)
        {
            double nextRunMinute = (((int)DateTime.Now.TimeOfDay.TotalMinutes) / 5) * 5 + 0.5;
            while (!stoppingToken.IsCancellationRequested)
            {
                int dayMinute = (((int)DateTime.Now.TimeOfDay.TotalMinutes) / 5) * 5;

                logger.LogInformation("InverterControlService - Checking Plan");
                _currentTouSettings = await GetCurrentInverterControlAsync();
                if (_currentTouSettings is null)
                {
                    CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "Waiting for TOU settings");
                    await Task.Delay(10000, stoppingToken);
                    continue;
                }

                bool? lowFeedinPrice;
                float? price;
                (lowFeedinPrice, price) = await CheckForLowFeedinPriceAsync();
                if (lowFeedinPrice is null)
                {
                    CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "Waiting for pricing information");
                    await Task.Delay(10000, stoppingToken);                   
                    continue;
                }
                if (lowFeedinPrice.Value)
                {
                    logger.LogInformation($"InverterControlService - Feed-In price is too low {price}", -price);
                    CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "Feed-In price is too low");
                    await Task.Delay(30000, stoppingToken);
                    continue;
                }
                
                if (settingsService.SettingsInverter.UseAutoEnergyBuy)
                {
                    if (!autoBuy ?? false)
                        logger.LogInformation("InverterControlService - Auto Buy is Enabled");
                }
                else if (autoBuy ?? true)
                    logger.LogInformation("InverterControlService - Auto Buy is Disabled");

                autoBuy = settingsService.SettingsInverter.UseAutoEnergyBuy;

                if (settingsService.SettingsInverter.UseAutoEnergySell)
                {
                    if (!autoSell ?? false || logger.IsEnabled(LogLevel.Trace))
                        logger.LogInformation("InverterControlService - Auto Sell is Enabled");
                }
                else if (autoSell ?? true || logger.IsEnabled(LogLevel.Trace))
                    logger.LogInformation("InverterControlService - Auto Sell is Disabled");

                autoSell = settingsService.SettingsInverter.UseAutoEnergySell;

                if (UseBuyOrSell)
                {
                    if (nextRunMinute <= DateTime.Now.TimeOfDay.TotalMinutes)
                    {
                        logger.LogTrace("InverterControlService - Checking at {time}", DateTime.Now.TimeOfDay);
                        await ManageInverterEnergyBuySellAsync(lowFeedinPrice.Value, stoppingToken);
                        nextRunMinute = dayMinute + 5.5;
                    }
                    else
                        logger.LogTrace("InverterControlService - Not Checking at {time}", DateTime.Now.TimeOfDay);
                }
                else
                {
                    CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "Auto Buy and Auto Sell are disabled");
                    logger.LogTrace("InverterControlService - No operation at {time}", DateTime.Now.TimeOfDay);
                }

                double secondsToNextRun = nextRunMinute * 60 - DateTime.Now.TimeOfDay.TotalSeconds;
                // Checks for low price every 10 seconds
                logger.LogTrace("InverterControlService - Delay for {seconds} seconds", secondsToNextRun);
                if (secondsToNextRun > 10 || secondsToNextRun < 0)
                    await Task.Delay(10000, stoppingToken);
                else
                    await Task.Delay((int)(secondsToNextRun * 1000.0), stoppingToken);
            }
        }

        private async Task<bool> ManageInverterEnergyBuySellAsync(bool haveLowFeedInPrice, CancellationToken stoppingToken)
        {
            if (strategyService.CurrentSaleIntervals.Length == 0)
            {
                logger.LogTrace("InverterControlService - No activity - Intervals not present");
                CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "Interval list is empty");
                return false;
            }

            bool haveLock = await strategyService.StrategyLock.WaitAsync(20000, stoppingToken);


            if (!haveLock)
            {
                logger.LogTrace("InverterControlService - Lock NOT acquired");
                CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "Strategy Lock NOT Acquired!");
                return false;
            }
            try
            {
                logger.LogTrace("InverterControlService - Lock acquired");
                int dayMinute = (((int)DateTime.Now.TimeOfDay.TotalMinutes) / 5) * 5;
                TimeSpan todNow = TimeSpan.FromMinutes(dayMinute);

                SettingsTimeOfUse_Modbus touSettings = _currentTouSettings!.CreateCopy();

                EnergySaleInterval currentInterval = strategyService.CurrentSaleIntervals[0];

                bool justUseSurplusSelling = false;
                double startSOCoffset = (settingsService.SettingsInverter.Capacity - currentInterval.BatteryStartCharge_kWh) * 100.0 / settingsService.SettingsInverter.Capacity;
                if (startSOCoffset < 0.97)
                {
                    double endSOCoffset = (settingsService.SettingsInverter.Capacity - currentInterval.BatteryEndCharge_kWh) * 100.0 / settingsService.SettingsInverter.Capacity;
                    // effectively only selling excess solar capacity after reaching full charge
                    justUseSurplusSelling = endSOCoffset < 0.97;
                }
 
                // Power provided by the battery - TOU not used to sell full charge surplus power
                ushort batSellPower = NormalizeSellingPower(currentInterval.BatteryToGrid_W, settingsService.SettingsInverter.SellingStepPower);
                logger.LogTrace("InverterControlService - batSellPower {batSellPower}", batSellPower);

                touSettings.TOUActive = true;

                // sellPower includes any surplus power available for sale - not just that coming from the battery
                // this allows TOU battery sale to occur withour curtailing any concurrent surplus power sales
                ushort sellPower = NormalizeSellingPower(
                    currentInterval.BatteryToGrid_W 
                    , settingsService.SettingsInverter.SellingStepPower);
                logger.LogTrace("InverterControlService - sellPower {sellPower}", sellPower);

                touSettings.SolarSellEnabled = true;
                int extraIntervals = 0;
                TimeSpan endTime = TimeSpan.FromDays(0);
                if (!justUseSurplusSelling && batSellPower > 0)
                {
                    touSettings.maxSellPower = sellPower;
                    extraIntervals = FindForwardSellingIntervals();
                    endTime = currentInterval.StartTime.TimeOfDay.Add(TimeSpan.FromMinutes((1 + extraIntervals) * 5));
                    if (endTime.Days > 0)
                        endTime.Add(TimeSpan.FromDays(-endTime.Days));
                    logger.LogTrace("InverterControlService - Selling selPower {sellPower} until endTime {endTime}", sellPower, endTime);
                    CurrentBuySellActivity = new BuySellActivity(BuySellType.Sell);
                }
                else
                {
                    if (justUseSurplusSelling)
                    {
                        touSettings.maxSellPower = sellPower;
                        logger.LogTrace("InverterControlService - Selling surplus only");
                        CurrentBuySellActivity = new BuySellActivity(BuySellType.SellSurplus);
                    }
                    else
                    {
                        touSettings.maxSellPower = (ushort)settingsService.SettingsInverter.MaxGridExport;
                        logger.LogTrace("InverterControlService - No active selling");
                        CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity);
                    }
                }

                touSettings.SystemWorkMode = TaranisInterfaces.DeyeSystemWorkMode.ZeroExportToLoad;
                touSettings.SolarSellEnabled = true;

                // Reset TOU table to default times and no selling from TOU
                {
                    TimeSpan[] defaultPeriods = SettingsTimeOfUse.DetaultTimePeriods;

                    for (int i = 0; i < SettingsTimeOfUse.DeyeTOU_Size; i++)
                        touSettings.TimePeriods[i].StartTime = defaultPeriods[i]; ;
                }

                int timePeriodIndex = todNow.Hours / 4;
                for (int i = 0; i < SettingsTimeOfUse.DeyeTOU_Size; i++)
                {
                    if (i == timePeriodIndex)
                    {
                        logger.LogTrace("InverterControlService - Selected index {timePeriodIndex}", timePeriodIndex);
                        // note - full charge surplus does not trigger TOU based sale
                        bool sell = (batSellPower > 0);
                        if (!autoSell!.Value || !sell || justUseSurplusSelling || haveLowFeedInPrice)
                        {
                            touSettings.TimePeriods[i].Sell = false;
                            touSettings.TimePeriods[i].GridCharge = false;
                        }
                        else
                        {
                            touSettings.TimePeriods[i].Sell = sell;                           
                            logger.LogTrace("InverterControlService - Selling");
                            touSettings.TimePeriods[i].StartTime = currentInterval.StartTime.TimeOfDay;
                            if (i < (SettingsTimeOfUse.DeyeTOU_Size - 1))
                            {
                                if (endTime < touSettings.TimePeriods[i + 1].EndTime)
                                    touSettings.TimePeriods[i + 1].StartTime = endTime;
                            }
                            else
                            {
                                if (endTime < touSettings.TimePeriods[i].StartTime)
                                    if (endTime < touSettings.TimePeriods[0].EndTime)
                                        touSettings.TimePeriods[0].StartTime = endTime;
                            }
                        }
                        if (autoBuy!.Value && currentInterval.GridToCharge_W > 0)
                        {
                            touSettings.TimePeriods[i].GridCharge = true;
                            touSettings.TimePeriods[i].BatterySOC = (ushort)(settingsService.SettingsInverter.GridStopCapacity * 100.0f / settingsService.SettingsInverter.Capacity);
                            // NOTE - Cannot Buy and Sell at the same time :)
                            CurrentBuySellActivity = new BuySellActivity(BuySellType.Buy);
                        }
                        else
                            touSettings.TimePeriods[i].GridCharge = false;
                    }
                    else
                    {
                        touSettings.TimePeriods[i].Sell = false;
                        touSettings.TimePeriods[i].GridCharge = false;
                    }
                }

                if (CurrentBuySellActivity.ActivityType == BuySellType.NoActivity)
                { 
                    if (currentInterval.SolarToLoad_W > 0)
                        if (currentInterval.BatteryToLoad_W == 0)
                            CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "Running & charging on Solar Only");
                        else
                            CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "Running on Battery & Solar");
                    else if (currentInterval.BatteryToLoad_W > 0)
                        CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "Running on Battery Only");
                    else
                        CurrentBuySellActivity = new BuySellActivity(BuySellType.NoActivity, "No Load or Charge Activity!!!");
                }

                await queryInverterService.SetCurrentInverterTOUAsync(touSettings);
                _currentTouSettings = touSettings;
            }
            catch (OperationCanceledException e)
            {
                // Expected when the service is stopped via Ctrl+C; exit gracefully.
            }
            catch (Exception e)
            {
                logger.LogError(e, "InverterControlService.ManageInverterEnergyBuySellAsync - Threw Unhandled Exception");
            }
            finally
            {
                if (haveLock)
                {
                    strategyService.StrategyLock.Release();
                    logger.LogTrace("InverterControlService - Lock released");
                }
            }
            return true;
        }

        public static ushort NormalizeSellingPower(double power, ushort step)
        {
            int temp = (int)(power + (step / 2));
            temp /= step;
            ushort normalizedPower = (ushort)(temp * step);
            // Only use steps to avoid excessive Modbus writes
            return normalizedPower;
        }

        private int FindForwardSellingIntervals()
        {
            int count = 0;
            for(int i = 1; i < strategyService.CurrentSaleIntervals.Length; i++)
            {
                if (strategyService.CurrentSaleIntervals[i].BatteryToGrid_W > 0.0)
                    count++;
                else
                    break;
            }
            return count;
        }

        private async Task<(bool?, float?)> CheckForLowFeedinPriceAsync()
        {
            await amberPriceService.AmberUtilities.ReadingInterval_Price_Ready.Task;
            currentPrices = amberPriceService.GetCurrentPriceRecord();

            if (currentPrices is null)
                return (null, null);

            // Note - Amber Feed-In is negative when you are paid for Feed-IN
            // positive if you are charged for Feed-In
            if (-currentPrices.ActualSellPrice < _minFeedInTarrif)
            {
                if (_energySellOn)
                {
                    await TurnOffSellAsync();
                    logger.LogInformation("InverterControlService.CheckForLowFeedinPriceAsync - >>>>>> Solar Sell OFF for acceptable Feed-In");
                }
                return (true, -currentPrices.ActualSellPrice);
            }
            else
            {
                if (!_energySellOn)
                {
                    await TurnOnSellAsync();
                    logger.LogInformation("InverterControlService.CheckForLowFeedinPriceAsync - >>>>>> Solar Sell ON for acceptable Feed-In");
                }
                return (false, -currentPrices.ActualSellPrice);
            }
        }

        private async Task TurnOffSellAsync()
        {
            SettingsTimeOfUse_Modbus touSettings = _currentTouSettings!.CreateCopy();
            touSettings.SystemWorkMode = TaranisInterfaces.DeyeSystemWorkMode.ZeroExportToLoad;

            // Turn off selling of energy surplus at full charge
            touSettings.SolarSellEnabled = false;

            // Turn of any current battery sell activities
            for (int i = 0; i < touSettings.TimePeriods.Length; i++)
                touSettings.TimePeriods[i].Sell = false;

            await queryInverterService.SetCurrentInverterTOUAsync(touSettings);
            _currentTouSettings = touSettings;
            _energySellOn = false;
        }

        private async Task TurnOnSellAsync()
        {
            SettingsTimeOfUse_Modbus touSettings = _currentTouSettings!.CreateCopy();
            touSettings.SystemWorkMode = TaranisInterfaces.DeyeSystemWorkMode.ZeroExportToLoad;
            touSettings.SolarSellEnabled = true;
            await queryInverterService.SetCurrentInverterTOUAsync(touSettings);
            _currentTouSettings = touSettings;
            _energySellOn = true;
        }

        /*
        private async Task CheckForLowFeedinPriceAsync()
        {
            await _amberPriceService.AmberUtilities.ReadingInterval_Price_Ready.Task;
            currentPrices = _amberPriceService.GetCurrentPriceRecord();

            if (currentPrices is null)
                return;

            // Note - Amber Feed-In is negative when you are paid for Feed-IN
            // positive if you are charged for Feed-In
            if (-currentPrices.ActualSellPrice < _minFeedInTarrif)
            {
                if (_solarSellOn)
                {
                    await TurnOffSolarSellAsync();
                    _solarSellWasDisabledForPrice = true;
                    logger.LogInformation("InverterControlService.CheckForLowFeedinPriceAsync - >>>>>> Solar Sell OFF for acceptable Feed-In");                }
            }
            else 
            {
                if (!_solarSellOn)
                {
                    await TurnOnSolarSellAsync();
                    _solarSellWasDisabledForPrice = false;
                    logger.LogInformation("InverterControlService.CheckForLowFeedinPriceAsync - >>>>>> Solar Sell ON for acceptable Feed-In");
                }
            }
        }

        private async Task CheckSolarSellManualChangeAsync()
        {
            if (_solarSellOn == _solarSellPreviousOn)
                return;

            if (_solarSellAutoOn && !_solarSellWasDisabledForPrice && !_solarSellOn)
            {
                // Solar Sell turned off manually so disable Auto Restore
                _solarSellAutoOn = false;
                logger.LogInformation("InverterControlService.CheckSolarSellManualChangeAsync - >>>>>> Solar Sell Auto-On disabled");
            }
            else if (!_solarSellAutoOn && !_solarSellWasDisabledForPrice && _solarSellOn)
            {
                // Solar Sell turned on manually so enable Auto On after price pause
                _solarSellAutoOn = true;
                logger.LogInformation("InverterControlService.CheckSolarSellManualChangeAsync - >>>>>> Solar Sell Auto-On enabled");
            }
        }

        private async Task TurnOffSolarSellAsync()
        {
            (int i, TimePeriod currentTimePeriod) = _currentTouSettings!.GetTimePeriodFor(DateTime.Now);
            if (currentTimePeriod.Sell || _currentTouSettings!.SolarSellEnabled)
            {
                await _queryInverterService.TurnOffInverterSellAsync(_currentTouSettings!.TimePeriods);
                _solarSellOn = false;
                _solarSellPreviousOn = false;
            }
        }

        private async Task TurnOnSolarSellAsync()
        {
            (_currentPeriodIndex, TimePeriod currentTimePeriod) = _currentTouSettings!.GetTimePeriodFor(
                DateTime.Now
            );
            await _queryInverterService.TurnOnInverterSellAsync(
                _currentPeriodIndex,
                _currentTouSettings!.TimePeriods
            );
            _solarSellOn = true;
            _solarSellPreviousOn = true;
        }
        */

        private async Task<SettingsTimeOfUse_Modbus?> GetCurrentInverterControlAsync()
        {
            SettingsTimeOfUse_Modbus? touSettings =
                await queryInverterService.GetCurrentInverterTOUAsync();
            if (touSettings != null)
            {
                (_currentPeriodIndex, TimePeriod currentTimePeriod) = touSettings.GetTimePeriodFor(
                    DateTime.Now
                );
                _energySellOn = currentTimePeriod.Sell || touSettings.SolarSellEnabled;
            }
            return touSettings;
        }
    }
}
