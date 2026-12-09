using System;
using System.Collections.Generic;
using System.Text;
using Serilog.Core;
using Settings;

namespace InverterAccessService.Services
{
    
    public class SettingsService : BackgroundService
    {
        private ServerSettings _serverSettings;
        private IInverterType _inverterType;
        private DeyeStaticConfig _staticConfig;
        private DeyeAuthorisationSettings _authorisationSettings;
        private DeyeServerSettings _deyeServerSettings;

        private SettingsAnalysis _settingsAnalysis;
        private SettingsBattery _settingsBattery;
        private SettingsInverter _settingsInverter;
        private SettingsInverterControl _settingsInverterControl;
        private SettingsTimeOfUse _settingsTimeOfUse;

        public ServerSettings ServerSettingsCopy
        {
            get
            {
                return _serverSettings with { };
            }
        }

        public ServerSettings ServerSettings
        {
            get
            {
                return _serverSettings;
            }
        }

        public IInverterType InverterType
        {
            get
            {
                return _inverterType;
            }
        }

        public DeyeStaticConfig DeyeStaticConfigCopy
        {
            get
            {
                return _staticConfig with { };
            }
        }

        public DeyeAuthorisationSettings AuthorisationSettingsCopy 
        { 
            get
            {
                return _authorisationSettings with { };
            }
        }

        public DeyeServerSettings DeyeServerSettingsCopy
        {
            get
            {
                return _deyeServerSettings with { };
            }
        }

        public SettingsAnalysis SettingsAnalysisCopy
        {
            get
            {
                return _settingsAnalysis with { };
            }
        }

        public SettingsAnalysis SettingsAnalysis
        {
            get
            {
                return _settingsAnalysis;
            }
        }

        public SettingsBattery SettingsBatteryCopy
        {
            get
            {
                return _settingsBattery with { }; 
            }
        }

        public SettingsBattery SettingsBattery
        {
            get
            {
                return _settingsBattery;
            }
        }

        public SettingsInverter SettingsInverter 
        {  
            get { return _settingsInverter; } 
            set { _settingsInverter = value; }
        }

        public SettingsInverter SettingsInverterCopy
        {
            get
            {
                return _settingsInverter with { };
            }
        }

        public SettingsInverterControl SettingsInverterControlCopy
        {
            get
            {
                return _settingsInverterControl with { };
            }
        }

        public SettingsInverterControl SettingsInverterControl
        {
            get
            {
                return _settingsInverterControl;
            }
            set
            {
                _settingsInverterControl = value;
            }
        }

        public SettingsTimeOfUse SettingsTimeOfUseCopy
        {
            get
            {
                return _settingsTimeOfUse with { };
            }
        }

        public SettingsTimeOfUse SettingsTimeOfUse
        {
            get
            {
                return _settingsTimeOfUse;
            }
        }

        private ILogger<SettingsService> logger;

        public SettingsService(ILogger<SettingsService> logger) 
        {
            this.logger = logger;

            DeyeInverterType.LoadDeyeInverterTypes();
            
            _staticConfig = DeyeStaticConfig.LoadSettings<DeyeStaticConfig>();
            _authorisationSettings = DeyeAuthorisationSettings.LoadSettings<DeyeAuthorisationSettings>();

            _deyeServerSettings = DeyeServerSettings.LoadSettings<DeyeServerSettings>();
            _serverSettings = ServerSettings.LoadSettings<ServerSettings>();
            _inverterType = InverterTypes.GetInverterType(_serverSettings.InverterManufacturer, _serverSettings.InverterModel);

            _settingsAnalysis = SettingsAnalysis.LoadSettings<SettingsAnalysis>();
            _settingsBattery = SettingsBattery.LoadSettings<SettingsBattery>();
            _settingsInverter = SettingsInverter.LoadSettings<SettingsInverter>();
            _settingsInverterControl = SettingsInverterControl.LoadSettings<SettingsInverterControl>();
            _settingsTimeOfUse = SettingsTimeOfUse.LoadSettings<SettingsTimeOfUse>();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("SettingsService - Starting");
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
                    logger.LogError(e, "SettingsService - Threw Unhandled Exception");
                    exception = e;
                }
                finally
                {
                    if (exception is not null && !stoppingToken.IsCancellationRequested)
                    {
                        logger.LogInformation("SettingsService - Retry after exception in 10 seconds");
                        await Task.Delay(10000, stoppingToken);
                    }
                }
            }
            logger.LogInformation("SettingsService - Stopping");
        }

        private async Task StartProcessingAsync(CancellationToken stoppingToken)
        {

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(20000, stoppingToken);
            }
        }
    }
}
