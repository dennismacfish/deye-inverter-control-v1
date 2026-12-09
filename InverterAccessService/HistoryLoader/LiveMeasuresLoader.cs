using AmberAccessUtilities;
using InverterAccessService.Services;
using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Text;
using TaranisInterfaces;
using InverterAccessService.InverterHistory;
using TaranisInterfaces.InverterReadings;
using Settings;
using InverterReading;


namespace InverterAccessService.HistoryLoader
{
    internal class ReadingCollector
    {
        internal ushort PV1Power;
        internal ushort PV2Power;
        internal ushort PV3Power;
        internal ushort PV4Power;

        internal double GridPower;
        internal double BatteryPower;
        internal double LoadUPSPower;
        internal double NonUPSPower;

        internal ushort count;
        internal IntervalDateTime startTime;

        internal ReadingCollector(DateTime startTime)
        {
            this.startTime = new IntervalDateTime(startTime, IntervalType.FiveMinute);
        }
    }

    public class LiveMeasuresLoader
    {
        private IInverterType inverterType;
        private ReadingIntervals_Inverter? fiveMinuteReadings;
        private ReadingCollector? currentCollector;

        public readonly TaskCompletionSource<bool> FiveMinuteReadings_Ready =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        
        public ReadingIntervals_Inverter? PublishedFiveMinuteReadings { get; private set; }
        
        private DateTime currentStartTime = DateTime.MinValue;

        public HistoryLoader_Energy HistoryLoader_Energy { get; private set; }

        private readonly SettingsService settingsService;
        private int solarModerationIntervals;
        private ILogger logger;

        public LiveMeasuresLoader(SettingsService settingsService, ILogger logger)
        {
            this.inverterType = settingsService.InverterType;
            this.logger = logger;
            HistoryLoader_Energy = new HistoryLoader_Energy(inverterType, 10, settingsService.SettingsAnalysis.AmberApiKey, logger);
            solarModerationIntervals = settingsService.SettingsInverterControl.SolarModerationIntervals;
        }

        public async Task<ReadingIntervals_Inverter?> GetFiveMinuteReadingsAsync(CancellationToken stoppingToken)
        {
            await FiveMinuteReadings_Ready.Task.WaitAsync(stoppingToken);
            if (stoppingToken.IsCancellationRequested)
            {
                return null;
            }
            return PublishedFiveMinuteReadings
                ?? throw new InvalidOperationException("Five-minute readings were not published.");
        }

        // Store 6 x 10 second readings ready for consolidation into the full day 5 minute readings
        public ReadingIntervals_Inverter NewDayReadings()
        {
            return new ReadingIntervals_Inverter(inverterType, IntervalType.TenSecond, currentStartTime, 6);
        }

        public void LoadCurrentReading(InverterReading.InverterReading readings, TaranisInterfaces.CurrentPriceRecord? currentPrices)
        {
            IntervalDateTime inTime = new IntervalDateTime(readings.ReadingTime, IntervalType.FiveMinute);
            if (currentCollector is null || fiveMinuteReadings is null)
            { 
                currentCollector = new ReadingCollector(readings.ReadingTime);
                fiveMinuteReadings = new ReadingIntervals_Inverter(inverterType, IntervalType.FiveMinute, inTime.DateTime, solarModerationIntervals);
            }

            int nextIndex = currentCollector.startTime.GetInterval(fiveMinuteReadings.StartTime.DateTime);

            // Start new collector every minute
            if (inTime.GetInterval(currentCollector.startTime.DateTime) > 0 
                || nextIndex >= solarModerationIntervals)
            {
                // Discard oldest five minutes to maintain just the last 60 minutes
                if (nextIndex >= solarModerationIntervals)
                {
                    ShiftIntervals(fiveMinuteReadings, inverterType);
                    nextIndex = solarModerationIntervals - 1;
                }
                // each five minutes gets a new collector
                currentCollector = new ReadingCollector(readings.ReadingTime);
            }
           
            currentCollector.PV1Power += readings.PV1Power ?? 0;
            currentCollector.PV2Power += readings.PV2Power ?? 0;
            currentCollector.PV3Power += readings.PV3Power ?? 0;
            currentCollector.PV4Power += readings.PV4Power ?? 0;

            currentCollector.GridPower += readings.GridPower ?? 0.0;
            currentCollector.BatteryPower += readings.InvBatPower ?? 0.0;
            currentCollector.LoadUPSPower += readings.InverterUPSPower ?? 0.0;
            currentCollector.NonUPSPower = 0.0;

            currentCollector.count++;

            PublishFiveMinuteReadings(nextIndex, currentPrices);
        }

        private void PublishFiveMinuteReadings(int lastIndex, TaranisInterfaces.CurrentPriceRecord? currentPrices)
        {
            ReadingInterval_Inverter currentInterval = fiveMinuteReadings!.Intervals[lastIndex];

            currentInterval.PV1Power = (ushort)(currentCollector!.PV1Power / currentCollector.count);
            currentInterval.PV2Power = (ushort)(currentCollector!.PV2Power / currentCollector.count);
            currentInterval.PV3Power = (ushort)(currentCollector!.PV3Power / currentCollector.count);
            currentInterval.PV4Power = (ushort)(currentCollector!.PV4Power / currentCollector.count);

            currentInterval.GridPower = (float)(currentCollector!.GridPower / (double)currentCollector.count);
            currentInterval.BatteryPower = (float)(currentCollector!.BatteryPower / (double)currentCollector.count);
            currentInterval.LoadUPSPower = (float)(currentCollector!.LoadUPSPower / (double)currentCollector.count);
            currentInterval.NonUPSPower = (float)(currentCollector!.NonUPSPower / (double)currentCollector.count);

            if (currentPrices is not null)
            {
                currentInterval.BuyPrice = currentPrices.ActualBuyPrice;
                currentInterval.SellPrice = currentPrices.ActualSellPrice;
            }

            if ((lastIndex + 1) < solarModerationIntervals)
            {
                ReadingInterval_Inverter avgInterval = CreateAverageInterval(lastIndex + 1, fiveMinuteReadings!);
                // fill the rest of the five minutes with the same power readings
                for (int i = lastIndex + 1; i < solarModerationIntervals; i++)
                {
                    fiveMinuteReadings.Intervals[i] = avgInterval.CreateCopy();
                    fiveMinuteReadings.Intervals[i].index = i;
                }
            }

            // publish this new set with a new minute included
            bool firstTime = PublishedFiveMinuteReadings is null;
            PublishedFiveMinuteReadings = (ReadingIntervals_Inverter)fiveMinuteReadings.CreateCopy();
            if (firstTime)
                FiveMinuteReadings_Ready.SetResult(true);
        }

        private ReadingInterval_Inverter CreateAverageInterval(int index, ReadingIntervals_Inverter readings)
        {
            ReadingInterval_Inverter avgInterval = readings.Intervals[0].CreateCopy();
            avgInterval.index = index;
            int count = 1;
            for(int i = 1; i < index; i++)
            {
                avgInterval.PV1Power += readings.Intervals[i].PV1Power;
                avgInterval.PV2Power += readings.Intervals[i].PV2Power;
                avgInterval.PV3Power += readings.Intervals[i].PV3Power;
                avgInterval.PV4Power += readings.Intervals[i].PV4Power;

                avgInterval.GridPower += readings.Intervals[i].GridPower;
                avgInterval.BatteryPower += readings.Intervals[i].BatteryPower;
                avgInterval.LoadUPSPower += readings.Intervals[i].LoadUPSPower;
                avgInterval.NonUPSPower = 0.0f;
                count++;
            }

            avgInterval.PV1Power = (ushort)(avgInterval.PV1Power / count);
            avgInterval.PV2Power = (ushort)(avgInterval.PV2Power / count);
            avgInterval.PV3Power = (ushort)(avgInterval.PV3Power / count);
            avgInterval.PV4Power = (ushort)(avgInterval.PV4Power / count);


            avgInterval.GridPower = (float)(avgInterval.GridPower / count);
            avgInterval.BatteryPower = (float)(avgInterval.BatteryPower / count);
            avgInterval.LoadUPSPower = (float)(avgInterval.LoadUPSPower / count);
            avgInterval.NonUPSPower = (float)(avgInterval.NonUPSPower / count);

            return avgInterval;
        }

        private void ShiftIntervals(ReadingIntervals_Inverter readings, IInverterType type)
        {
            ReadingInterval_Inverter[] newIntervals = new ReadingInterval_Inverter[solarModerationIntervals];
            for(int i = 1; i < solarModerationIntervals; i++)
            {
                newIntervals[i - 1] = readings.Intervals[i];
                newIntervals[i - 1].index = i - 1;
            }
            newIntervals[solarModerationIntervals - 1] = new ReadingInterval_Inverter(readings, solarModerationIntervals - 1, type.StringCount, type.PowerCount, type.EnergyCount);
            readings.Intervals = newIntervals;
            readings.StartTime = new IntervalDateTime(readings.StartTime.DateTime.AddMinutes(1.0), IntervalType.Minute);
        }
    }
}
