
using CommunityToolkit.Mvvm.DependencyInjection;
using InverterAccessService.InverterHistory;
using Settings;
using TaranisInterfaces;

namespace InverterAccessService.BuySellStrategies
{
    public class BuySellStrategyControl 
    {
        private BuySellStrategy_Core buySellStrategy_Core;
        private ISellStrategy sellStrategy_Main;
        private IBuyStrategy buyStrategy_Main;

        internal BuySellStrategyControl(
            Settings.SettingsAnalysis settingsAnalysis,
            Settings.SettingsInverter settingsInverter,
            ReadingIntervals_SolarForecast readingIntervals_SolarForecast,
            ReadingIntervals_LoadEstimate readingIntervals_LoadEstimate,
            ReadingIntervals_Price readingIntervalsPrice,
            ReadingIntervals_Inverter currentReadings,
            bool startIntervalChanged,
            ILogger logger
        ) 
        {
            buySellStrategy_Core = new BuySellStrategy_Core(settingsAnalysis, settingsInverter, readingIntervals_SolarForecast, readingIntervals_LoadEstimate, readingIntervalsPrice, currentReadings, startIntervalChanged, logger);
            sellStrategy_Main = new SellStrategy_Main_New(buySellStrategy_Core);
            buyStrategy_Main = new BuyStrategy_Main(buySellStrategy_Core);
        }

        public (DateTime startTime, EnergySaleInterval[] buySellIntervals) ExecuteBuyAndSell(ushort SOC)
        {
            DateTime startTime;
            EnergySaleInterval[] buySellIntervals;
            (startTime, buySellIntervals) = sellStrategy_Main.CalculateSellIntervals(
                    buySellStrategy_Core.SettingsInverter.Capacity * ((float)SOC / 100.0f));

            buyStrategy_Main.CalculateBuyIntervals(buySellIntervals);

            return (startTime, buySellIntervals);
        }

        
    }
}
