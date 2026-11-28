namespace TestBed
{
    using AmberAccessUtilities;
    using DeyeEnergyUtilities;
    using InverterHistory;
    using TaranisInterfaces;
    using Settings;
    

    internal class Program
    {    
        static void Main()
        {
            //string apiKey = "psk_977a2a19670c65e9f782fd63b9f51d8c";

            InverterStrategyService service = new InverterStrategyService();
            service.ExecuteAsync(new CancellationToken()).GetAwaiter().GetResult();

            //SettingsBattery settingsBattery = new SettingsBattery();
            //SettingsAnalysis settingsAnalysis = new SettingsAnalysis();
            //AnalysisIntervals analysisIntervals = new AnalysisIntervals( settingsAnalysis, settingsBattery, SolarForecast, LoadEstimate);
            //analysisIntervals.CalculateIntervals(15.0f);
            //EnergyPriceRecord[]? records = amber.LoadDayPrices(DateTime.Today.Date);
        }
    }

    public class InverterStrategyService
    {
        public ReadingIntervals_SolarForecast SolarForecast { get; private set; }
        public ReadingIntervals_LoadEstimate LoadEstimate { get; private set; }
        public ReadingIntervals_Price CurrentPriceRecords { get; private set; }

        private static Settings.SettingsInverter settingsBattery = new SettingsInverter();
        private static Settings.SettingsAnalysis settingsAnalysis = new SettingsAnalysis();

        private DateTime? loadedDateEstimates = null;

        public InverterStrategyService( )
        {
            //_queryInverterService = queryInverterService;
            //_amberPriceService = amberPriceService;
        }

        public async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await StartProcessingAsync(stoppingToken);
            }
        }

        public async Task StartProcessingAsync(CancellationToken stoppingToken)
        {
            SettingsAnalysis sa = new SettingsAnalysis();
            AmberUtilities amber = new AmberUtilities(sa.AmberApiKey); 
            while (!stoppingToken.IsCancellationRequested)
            {
                ushort SOC = 40;
                ReadingIntervals_Price CurrentPriceRecords = await amber.LoadDayPricesAsync(DateTime.Now);              

                DateTime calcTime = IntervalDateTime.AlignDateTime(DateTime.Now, IntervalType.FiveMinute);
                if (loadedDateEstimates == null || loadedDateEstimates.Value.Date != calcTime.Date)
                {
                    loadedDateEstimates = calcTime;
                    //(SolarForecast, LoadEstimate) = await ForecastSolarAndLoad.CalcForecastSolarAndLoadAsync(calcTime, IntervalType.FiveMinute, 10);
                }
                ReadingIntervals_Base<ReadingInterval_SolarForecast>.ResetStartTime(SolarForecast, calcTime);
                ReadingIntervals_Base<ReadingInterval_LoadEstimate>.ResetStartTime(LoadEstimate, calcTime);
                // Note ResetStartTime overwrites the Intervals array in the shallow copy
                // - not affecting the original Intervals
                ReadingIntervals_Base<ReadingInterval_Price>.ResetStartTime(CurrentPriceRecords, calcTime);

                //AnalysisIntervals analysisIntervals = new AnalysisIntervals(settingsAnalysis, settingsBattery, SolarForecast, LoadEstimate, CurrentPriceRecords);

                DateTime startTime;
                //EnergySaleInterval[] saleIntervals;
                //(startTime, saleIntervals) = analysisIntervals.CalculateIntervals(settingsBattery.Capacity * ((float)SOC / 100.0f));

                await Task.Delay(15000, stoppingToken);
            }
        } 
    }     
}
