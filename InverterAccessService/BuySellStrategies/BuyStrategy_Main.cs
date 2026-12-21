using Settings;
using System;
using System.Collections.Generic;
using System.Text;

namespace InverterAccessService.BuySellStrategies
{
    internal class BuyStrategy_Main : IBuyStrategy
    {
        private BuySellStrategy_Core BuySellStrategy_Core { get; init; }
        internal EnergyInterval[] Intervals { get { return BuySellStrategy_Core.Intervals; } }
        internal SettingsAnalysis SettingsAnalysis { get { return BuySellStrategy_Core.SettingsAnalysis; } }
        internal SettingsInverter SettingsInverter { get { return BuySellStrategy_Core.SettingsInverter; } }
        internal DateTime StartTime { get { return BuySellStrategy_Core.StartTime; } }
        internal DateTime Sunrise { get { return BuySellStrategy_Core.Sunrise; } }
        internal DateTime Sunset { get { return BuySellStrategy_Core.Sunset; } }
        internal int SunriseIndex { get { return BuySellStrategy_Core.SunriseIndex; } }
        internal ILogger Logger { get { return BuySellStrategy_Core.Logger; } }

        public BuyStrategy_Main(BuySellStrategy_Core buySellStrategy_Core)
        {
            BuySellStrategy_Core = buySellStrategy_Core;
        }

        private int gridStartIndex = int.MaxValue;
        private int gridStopIndex = -1;
        private int gridMinIndex = -1;
        private double minBatCharge_kWh;

        public void CalculateBuyIntervals(EnergySaleInterval[] buySellIntervals)
        {
            FindBatLowRange(buySellIntervals);
            if (gridStartIndex == int.MaxValue)
                return;

            // Build a list of all intervals that qualify for buying 
            // List is sorted ascending by NormalizedPrice then Ascending by index within NormalizedPrice
            List<PricePoint> candidateBuyPoints = PriceGroups.GetSortedBuyPricePoints(Intervals, gridStartIndex);

            List<PriceIndexRange> buyRangeLists;
            buyRangeLists = PriceGroups.BuildPriceIndexRanges(candidateBuyPoints, SettingsInverter.BuyPriceTolerance);

            double energyRequired_kWh = SettingsInverter.GridStopCapacity - minBatCharge_kWh;
            bool isComplete = false;
            foreach (PriceIndexRange range in buyRangeLists)
            {
                foreach(IndexRange indexRange in range.IndexRanges)
                {
                    foreach(PricePoint point in indexRange.PricePoints)
                    {
                        double energyAvailable_kWh = BuySellStrategy_Core.IntervalEnergyFromPower(SettingsInverter.MaxBatteryChargePower);
                        if (energyAvailable_kWh < energyRequired_kWh)
                        { 
                            energyAvailable_kWh = energyRequired_kWh;
                            isComplete = true;
                        }
                        double intervalBuyPower_W = BuySellStrategy_Core.IntervalPowerFromEnergy(energyAvailable_kWh);
                        energyRequired_kWh -= energyAvailable_kWh;

                        buySellIntervals[point.Index].GridToCharge_W = intervalBuyPower_W;

                        BuySellStrategy_Core.AdjustStartEndCharge(
                            buySellIntervals,
                            point.Index + 1,
                            buySellIntervals[point.Index].BatteryEndCharge_kWh
                        );

                        if (isComplete)
                            break;
                    }
                    if (isComplete)
                        break;
                }
                if (isComplete)
                    break;
            }
        }

        private void FindBatLowRange(EnergySaleInterval[] buySellIntervals)
        {
            for(int i = 0; i < buySellIntervals.Length; i++)
            {
                if (buySellIntervals[i].BatteryEndCharge_kWh <= SettingsInverter.GridStartCapacity)
                {
                    if (gridStartIndex > i)
                        gridStartIndex = i;
                    if (gridMinIndex == -1 || buySellIntervals[i].BatteryEndCharge_kWh < minBatCharge_kWh)
                        minBatCharge_kWh = buySellIntervals[i].BatteryEndCharge_kWh;
                }
                if (buySellIntervals[i].BatteryEndCharge_kWh <= SettingsInverter.GridStopCapacity)
                {
                    if (gridStopIndex < i)
                        gridStopIndex = i;
                }
            }
        }

        private void FindBuyRanges()
        {

        }
    }
}
