

using InverterAccessService.Utilities;
using Settings;
using TaranisInterfaces;
using TaranisInterfaces.InverterReadings;
using InverterAccessService.ModbusUtilities;

namespace InverterAccessService.Services
{
    
    public class QueryInverterService(InverterViaTCP inverterViaTCP, ILoggerFactory loggerFactory, ILogger<QueryInverterService> logger) : BackgroundService
    {
        public float CurrentSolarForecastFactor { get; set; } = 1.0f;
        private bool firstTime = true;
        private InverterPowerReading? powerReading;
        public InverterPowerReading PowerReading
        {
            get
            {
                if (powerReading is null)
                    throw new Exception("PowerReading is null - use EnergyAndPower_Ready");
                return powerReading;
            }

        }
        private InverterEnergyReading? energyReading;
        public InverterEnergyReading EnergyReading
        {
            get
            {
                if (energyReading is null)
                    throw new Exception("EnergyReading is null - use EnergyAndPower_Ready");
                return energyReading;
            }

        }

        public bool UseAutoBuyAndSell { get; private set; } = true;
        public readonly TaskCompletionSource<bool> EnergyAndPower_Ready = new();

        public static AsyncRequestQueue<InverterReading.InverterReading> InverterReadingQueue = new AsyncRequestQueue<InverterReading.InverterReading>();

        private CancellationToken _stoppingToken;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("QueryInverterService - Starting");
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
                    logger.LogError(e, "QueryInverterService - Threw Unhandled Exception");
                    exception = e;
                }
                finally
                {
                    if (exception is not null && !stoppingToken.IsCancellationRequested)
                    {
                        logger.LogInformation("QueryInverterService - Retry after exception in 10 seconds");
                        await Task.Delay(10000, stoppingToken);
                    }
                }
            }
            logger.LogInformation("QueryInverterService - Stopping");
        }

        public async Task StartProcessingAsync(CancellationToken stoppingToken)
        {
            _stoppingToken = stoppingToken;
            InverterReading.InverterReading inverterReading = new InverterReading.InverterReading();

            //var (notificationController, signalR_Server) = ConfigureSignalRServer();

            DateTime nextIntervalTime = GetIntervalTime(1);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    int count = 0;
                    while (!stoppingToken.IsCancellationRequested)
                    {
                        AttributeGroupId[] attributeGroupIds = new AttributeGroupId[2];
                        attributeGroupIds[0] = AttributeGroupId.Power;
                        attributeGroupIds[1] = AttributeGroupId.DayEnergy;

                        var registerRanges = await inverterViaTCP.ReadModbusAsync(attributeGroupIds);
                        if (registerRanges == null)
                        {
                            await Task.Delay(500, stoppingToken);
                            continue;
                        }

                        inverterReading.LoadModbusValues(registerRanges[0]);
                        powerReading = inverterReading.GetPowerReading();
                        powerReading.CurrentSolarForecastFactor = CurrentSolarForecastFactor;
                        await InverterHub.NotificationController.SendPowerReadings(powerReading);

                        inverterReading.LoadModbusValues(registerRanges[1]);
                        energyReading = inverterReading.GetEnergyReading();
                        if (firstTime)
                        {
                            EnergyAndPower_Ready.SetResult(true);
                            firstTime = false;
                        }
                        await InverterHub.NotificationController.SendEnergyReadings(energyReading);

                        if (++count == 5) count = 0;

                        TimeSpan diff = nextIntervalTime - DateTime.Now;
                        if (diff <= TimeSpan.Zero)
                        {
                            inverterReading.ReadingTime = nextIntervalTime;
                            await InverterReadingQueue.EnqueueRequestAsync(inverterReading, logger);
                            inverterReading = new InverterReading.InverterReading();
                            nextIntervalTime = GetIntervalTime(0);
                        }

                        diff = nextIntervalTime - DateTime.Now;
                        if (diff > TimeSpan.Zero)
                            try { await Task.Delay((int)diff.TotalMilliseconds, stoppingToken); }
                            catch
                            {
                                break;
                            }
                    }
                }
                catch (OperationCanceledException)
                {
                    // shutting down
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "QueryInverterService.StartProcessingAsync - Connection Error");
                }
            }      
        }

        public async Task<SettingsTimeOfUse_Modbus?> GetCurrentInverterTOUAsync()
        {
            if (_stoppingToken.IsCancellationRequested)
                return null;

            AttributeGroupId[] attributeGroupIds = SettingsTimeOfUse_Modbus.GetAttributeGroups();

            var registerRanges = await inverterViaTCP.ReadModbusAsync(attributeGroupIds);
            if (registerRanges is null)
            {
                await Task.Delay(500, _stoppingToken);
                return null;
            }
            SettingsTimeOfUse_Modbus touSettings = SettingsTimeOfUse_Modbus.CreateFromModbus(registerRanges);
            touSettings.UseAutoBuyAndSell = UseAutoBuyAndSell;

            if (logger.IsEnabled(LogLevel.Trace))
            {
                logger.LogTrace("QueryInverterService.GetCurrentInverterTOUAsync: {settings}", touSettings);
                // LogTouTimePeriods(touSettings.TimePeriods);
            }

            return touSettings;
        }

        private void LogTouTimePeriods(TimePeriod[] periods)
        {
            if (!logger.IsEnabled(LogLevel.Trace))
                return;
            int i = 0;
            foreach (var period in periods)
            {
                logger.LogTrace("Period {i}: {period}", i, period.FormatForLogKeyDetails());
                i++;
            }
        }

        public async Task SetCurrentInverterTOUAsync(SettingsTimeOfUse_Modbus settings)
        {
            if (_stoppingToken.IsCancellationRequested)
                return;

            if (logger.IsEnabled(LogLevel.Trace))
            {
                logger.LogTrace("QueryInverterService.SetCurrentInverterTOUAsync Saving InverterControl: {settings}", settings.FormatForLogKeyDetails());
                LogTouTimePeriods(settings.TimePeriods);
            }

            UseAutoBuyAndSell = settings.UseAutoBuyAndSell;

            RegisterRangeForGroupId[] registerRanges = settings.StoreModbusValues();
            await inverterViaTCP.WriteRegisterRangeValuesAsync(registerRanges);
  
            return;
        }

        /*
        public async Task TurnOffInverterSellAsync(TimePeriod[] timePeriods)
        {
            ushort[] values = new ushort[timePeriods.Length];
            for (int i = 0; i < timePeriods.Length; i++)
            {
                timePeriods[i].Sell = false;
                values[i] = timePeriods[i].ControlBits;
            }
            await inverterViaTCP.WriteModbusRegistersAsync(InverterAttributeType.TOUCtlBitsTime1, 0, values);
            values = new ushort[1];
            values[0] = 0;
            await inverterViaTCP.WriteModbusRegistersAsync(InverterAttributeType.SolarSellEnable, 0, values);
        }

        public async Task TurnOnInverterSellAsync(int currentPeriodIndex, TimePeriod[] timePeriods)
        {
            ushort[] values = new ushort[timePeriods.Length];
            for (int i = 0; i < timePeriods.Length; i++)
            {
                if (i == currentPeriodIndex)
                    timePeriods[i].Sell = true;
                else
                    timePeriods[i].Sell = false;
                values[i] = timePeriods[i].ControlBits;
            }
            await inverterViaTCP.WriteModbusRegistersAsync(InverterAttributeType.TOUCtlBitsTime1, 0, values);
            values = new ushort[1];
            values[0] = 1;
            await inverterViaTCP.WriteModbusRegistersAsync(InverterAttributeType.SolarSellEnable, 0, values);
        }
        */

        private static DateTime GetIntervalTime(int intervalOffset)
        {
            DateTime nowTime = DateTime.Now;
            DateTime eventTime = new DateTime(nowTime.Year, nowTime.Month, nowTime.Day, 
                nowTime.Hour, nowTime.Minute, (nowTime.Second / 10) * 10);
            eventTime = eventTime.AddSeconds((intervalOffset + 1) * 10);

            return eventTime;
        }
    }
}
