using System;
using System.Collections.Generic;
using System.Text;
using InverterAccessService.BuySellStrategies;

using Settings;


namespace InverterAccessService.Services
{
    internal class InverterControlService : BackgroundService
    {
        private InverterStrategyService _strategyService;
        private AmberPriceService _amberPriceService;
        private QueryInverterService _queryInverterService;
        private SettingsService _settingsService;

        // Solar Sell currently enabled
        // Initial state detected at startup - records initial manual state
        private bool _energySellOn = true;

        // Used to detect manual Solar Sell Changes
        private bool _solarSellPreviousOn = false;

        // Indicates when this service has disabled Solar Sell due to negative Feed-In Price
        private bool _solarSellWasDisabledForPrice = false;

        private bool _solarSellAutoOn = true;
        private float _minFeedInTarrif = 0.001f; // Default - Allow feed-in for any price above zero

        private SettingsTimeOfUse_Modbus? _currentTouSettings;
        private SettingsInverterControl? _settingsInverterControl;

        private int _currentPeriodIndex;
        private ILogger<InverterControlService> logger;
        private ILoggerFactory loggerFactory;

        private bool? prevAutoBuySell = null;

        public InverterControlService(
            InverterStrategyService strategyService,
            QueryInverterService queryInverterService,
            AmberPriceService amberPriceService,
            SettingsService settingsService,
            ILoggerFactory loggerFactory,
            ILogger<InverterControlService> logger
        )
        {
            _strategyService = strategyService;
            _queryInverterService = queryInverterService;
            _amberPriceService = amberPriceService;
            _settingsService = settingsService;
            this.logger = logger;
        }

        private TaranisInterfaces.CurrentPriceRecord? currentPrices;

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
            bool starting = true;

            while (!stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation("InverterControlService - Checking Plan");
                _currentTouSettings = await GetCurrentInverterControlAsync();
                _settingsInverterControl = _settingsService.SettingsInverterControl;

                bool? lowFeedinPrice = await CheckForLowFeedinPriceAsync();
                if (lowFeedinPrice is null)
                {
                    await Task.Delay(10000, stoppingToken);
                    continue;
                }

                bool success = false;
                if (!lowFeedinPrice.Value)
                {
                    if (_currentTouSettings != null && _currentTouSettings.UseAutoBuyAndSell)
                    {
                        if (prevAutoBuySell ?? false)
                            logger.LogInformation("InverterControlService - Auto Buy / Sell is Enabled");

                        if (starting)
                        {
                            //_solarSellAutoOn = _solarSellOn;
                            _solarSellPreviousOn = _energySellOn;
                            starting = false;
                        }

                        // Note - Sell only at this point - Buy is a TBI feature
                        if (_settingsInverterControl.UseAutoEnergySell)
                            success = await ManageInverterEnergySellNewAsync(stoppingToken);

                        //await CheckSolarSellManualChangeAsync();              
                    }
                    else if (prevAutoBuySell ?? true)
                        logger.LogInformation("InverterControlService - Auto Buy / Sell is Disabled");

                    prevAutoBuySell = (_currentTouSettings is not null) ? _currentTouSettings.UseAutoBuyAndSell : null;
                }
                int dayMinute = (((int)DateTime.Now.TimeOfDay.TotalMinutes) / 5) * 5;
                int nextRunMinute = dayMinute + 5 + 1;
                double delay = (nextRunMinute - DateTime.Now.TimeOfDay.TotalMinutes) * 60000;
                if (success)
                {
                    if (delay > 0.0)
                        await Task.Delay((int)delay, stoppingToken);
                }
                else
                {
                    await Task.Delay(10000, stoppingToken);
                }
            }
        }

        private int prevSalesPeriod = -1;

        private async Task ManageInverterEnergySellAsync(CancellationToken stoppingToken)
        {
            int dayMinute = (((int)DateTime.Now.TimeOfDay.TotalMinutes) / 5) * 5;
            TimeSpan todNow = TimeSpan.FromMinutes(dayMinute); 
            int timePeriodIndex = todNow.Hours / 4;
            int salesPeriod = (int)dayMinute / 5;
            //if (salesPeriod == prevSalesPeriod)
            //    return;
            prevSalesPeriod = salesPeriod;
            if (_strategyService.CurrentSaleIntervals.Length == 0)
                return;

            SettingsTimeOfUse_Modbus touSettings = _currentTouSettings!.CreateCopy();

            touSettings.TOUActive = true;

            {
                TimeSpan[] defaultPeriods = SettingsTimeOfUse.DetaultTimePeriods;

                for (int i = 0; i < SettingsTimeOfUse.DeyeTOU_Size; i++)
                    touSettings.TimePeriods[i].StartTime = defaultPeriods[i]; ;
            }

            foreach (var period in touSettings.TimePeriods)
                period.Sell = false;

            // I do not understand why it rarely sells from interval 0
            // as a work around I sell interval 1` early if interval 0 is not selling
            // energy levels will self correct once the change in SOC is detected
            EnergySaleInterval currentInterval = _strategyService.CurrentSaleIntervals[0];
            //if ((currentInterval.TotalSellPower) < 500.0)
            //    currentInterval = _strategyService.CurrentSaleIntervals[1];

            if ((currentInterval.BatteryToGrid_W) >= 500.0)
            {
                if (logger.IsEnabled(LogLevel.Trace))
                    logger.LogTrace("InverterControlService.ManageInverterEnergySell - Selling: {power}", currentInterval.BatteryToGrid_W);

                // Handle the case where battery is discharging to grid
                touSettings.TimePeriods[timePeriodIndex].Sell = true;
                // Only use 500 watt steps to avoid excessive Modbus writes
                //int power = (int)(currentInterval.BatteryToGrid_W + currentInterval.BatteryToLoad_W + currentInterval.PowerLoss_W);
                // Note use actual power to ensure the battery emits enough to meet actual load rather than predicted load
                double loadPower_kW =_queryInverterService.PowerReading.LoadUPSPower ?? 0.0;
                int power = (int)(currentInterval.BatteryToGrid_W + loadPower_kW * 1000.0 + currentInterval.PowerLoss_W);
                touSettings.TimePeriods[timePeriodIndex].Power = (ushort)((power / 500) * 500);
                    
                if (timePeriodIndex < 5)
                    touSettings.TimePeriods[timePeriodIndex + 1].StartTime = todNow.Add(new TimeSpan(0, 5, 0));
                else
                {
                    touSettings.TimePeriods[0].StartTime = todNow.Add(new TimeSpan(0, 5, 0));
                }
                touSettings.TimePeriods[timePeriodIndex].StartTime = todNow;

                logger.LogInformation("InverterControlService.ManageInverterEnergySellAsync Selling for 5 min at Time {time} Power {power}W"
                    ,touSettings.TimePeriods[timePeriodIndex].StartTime
                    , touSettings.TimePeriods[timePeriodIndex].Power);
            }
            
            await _queryInverterService.SetCurrentInverterTOUAsync(touSettings);
            _currentTouSettings = touSettings;
        }

        private async Task<bool> ManageInverterEnergySellNewAsync(CancellationToken stoppingToken)
        {
            if (_strategyService.CurrentSaleIntervals.Length == 0)
                return false;

            int dayMinute = (((int)DateTime.Now.TimeOfDay.TotalMinutes) / 5) * 5;
            TimeSpan todNow = TimeSpan.FromMinutes(dayMinute);

            SettingsTimeOfUse_Modbus touSettings = _currentTouSettings!.CreateCopy();


            EnergySaleInterval currentInterval = _strategyService.CurrentSaleIntervals[0];

            ushort batSellPower = NormalizeSellingPower(currentInterval.BatteryToGrid_W, 2000);
            //bool useTOU = sellPower > 0;


            // This control method requires Selling First Mode


            touSettings.TOUActive = true;
            ushort sellPower = NormalizeSellingPower(currentInterval.BatteryToGrid_W + currentInterval.SolarToGrid_W + currentInterval.SolarAvailable_W, 2000);
            touSettings.SolarSellEnabled = true;
            if (batSellPower > 0)
                touSettings.maxSellPower = sellPower;
            else
                touSettings.maxSellPower = (ushort)_settingsService.SettingsInverter.MaxGridExport;

            touSettings.SystemWorkMode = TaranisInterfaces.DeyeSystemWorkMode.ZeroExportToLoad;
            touSettings.SolarSellEnabled = true;

            //else
            //{
            //    touSettings.maxSellPower = (ushort)_settingsService.SettingsInverter.MaxBatteryDischargePower;
            //    touSettings.SystemWorkMode = TaranisInterfaces.DeyeSystemWorkMode.SellingFirst;
            //}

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
                    touSettings.TimePeriods[i].Sell = (batSellPower > 0);
                }
                else
                {
                    touSettings.TimePeriods[i].Sell = false;
                }
            }

            logger.LogInformation("InverterControlService.ManageInverterEnergySellAsync Selling - Power {power}W"
                , sellPower);
 
            await _queryInverterService.SetCurrentInverterTOUAsync(touSettings);
            _currentTouSettings = touSettings;
            return true;
        }

        private ushort NormalizeSellingPower(double power, ushort step)
        {
            int temp = (int)(power + (step / 2));
            temp /= step;
            ushort normalizedPower = (ushort)(temp * step);
            // Only use steps to avoid excessive Modbus writes
            return normalizedPower;
        }

        private async Task<bool?> CheckForLowFeedinPriceAsync()
        {
            await _amberPriceService.AmberUtilities.ReadingInterval_Price_Ready.Task;
            currentPrices = _amberPriceService.GetCurrentPriceRecord();

            if (currentPrices is null)
                return null;

            // Note - Amber Feed-In is negative when you are paid for Feed-IN
            // positive if you are charged for Feed-In
            if (-currentPrices.ActualSellPrice < _minFeedInTarrif)
            {
                if (_energySellOn)
                {
                    await TurnOffSellAsync();
                    _solarSellWasDisabledForPrice = true;
                    logger.LogInformation("InverterControlService.CheckForLowFeedinPriceAsync - >>>>>> Solar Sell OFF for acceptable Feed-In");
                }
                return true;
            }
            else
            {
                if (!_energySellOn)
                {
                    await TurnOnSellAsync();
                    _solarSellWasDisabledForPrice = false;
                    logger.LogInformation("InverterControlService.CheckForLowFeedinPriceAsync - >>>>>> Solar Sell ON for acceptable Feed-In");
                }
                return false;
            }
        }

        private async Task TurnOffSellAsync()
        {
            SettingsTimeOfUse_Modbus touSettings = _currentTouSettings!.CreateCopy();
            touSettings.SystemWorkMode = TaranisInterfaces.DeyeSystemWorkMode.ZeroExportToLoad;
            touSettings.SolarSellEnabled = false;
            await _queryInverterService.SetCurrentInverterTOUAsync(touSettings);
            _currentTouSettings = touSettings;
            _energySellOn = false;
        }

        private async Task TurnOnSellAsync()
        {
            SettingsTimeOfUse_Modbus touSettings = _currentTouSettings!.CreateCopy();
            touSettings.SystemWorkMode = TaranisInterfaces.DeyeSystemWorkMode.ZeroExportToLoad;
            touSettings.SolarSellEnabled = true;
            await _queryInverterService.SetCurrentInverterTOUAsync(touSettings);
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
                await _queryInverterService.GetCurrentInverterTOUAsync();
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
