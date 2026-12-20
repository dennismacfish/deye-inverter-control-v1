using InverterAccessService.BuySellStrategies;
using Settings;
using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using InverterAccessService.InverterHistory;
using AmberElectricityAPI.Models;

namespace InverterAccessService.BuySellStrategies
{

    public class SellStrategy_Main : ISellStrategy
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

        public SellStrategy_Main( BuySellStrategy_Core buySellStrategy_Core)
        {
            BuySellStrategy_Core = buySellStrategy_Core;
        }


        // Calculate power and energy movements in each interval
        //
        public (DateTime, EnergySaleInterval[]) CalculateSellIntervals(float initialBatteryCharge)
        {
            double prevBattEnergy = initialBatteryCharge; // Initial battery charge in kWh
            for (int i = 0; i < Intervals.Length; i++)
            {
                // Allocate available solar to load and to charge battery when battery is below max capacity.
                // Result is each EnergyInterval has an estimated battery capacity
                // and an amount of surplus solar (if any)
                prevBattEnergy = Intervals[i].AllocateAvailableSolar(prevBattEnergy);
            }

            // Scan all EnergyIntervals and calculate the minimum allowable battry charge in each interval
            // Selling operations on any interval are not allowed to cause any of the subsequent intervals to drop
            // below the limit calculated for that interval
            CalcMinIntervalBatCharge(Intervals, SettingsInverter.MinSellCapacity, SettingsInverter.Capacity, BuySellStrategy_Core.SunriseIndex);

            // Calculate the optimal selling intervals based upon forecast prices
            return (StartTime, CalculateIntervalsWithBatterySell());
        }

        // Calculate the optimal selling intervals based upon forecast prices
        private EnergySaleInterval[] CalculateIntervalsWithBatterySell()
        {
            if (Logger.IsEnabled(LogLevel.Trace))
                Logger.LogTrace("AnalysisIntervals.CalculateIntervalsWithBatterySell Sunrise: {date}"
                    , Sunrise);

            // Build a list of all intervals that qualify for selling based upon forecast sell price
            // List is sorted descending by NormalizedPrice then Ascending by index within NormalizedPrice
            List<PricePoint> candidateSellPoints = PriceGroups.GetSortedSellPricePoints(SettingsInverter.MinSellPrice, Intervals);

            // Build a list of selling intervals that occur before the next sunrise
            List<PricePoint> candidateEarlySellPoints = new List<PricePoint>();
            foreach (var point in candidateSellPoints)
                if (point.Index <= SunriseIndex)
                    candidateEarlySellPoints.Add(point);

            // Build a list of selling intervals that occur after the next sunrise
            List<PricePoint> candidateLateSellPoints = new List<PricePoint>();
            foreach (var point in candidateSellPoints)
                if (point.Index > SunriseIndex)
                    candidateLateSellPoints.Add(point);

            List<PriceIndexRange> earlyImplementationLists;
            List<PriceIndexRange> lateImplementationLists;

            // Build a list of selling interval ranges where each range contains contiguous intervals
            // Intervals are included in a range if their prices are within a certain tolerance of each other

            // Separate range lists for before and after sunrise
            earlyImplementationLists = PriceGroups.BuildPriceIndexRanges(candidateEarlySellPoints);
            lateImplementationLists = PriceGroups.BuildPriceIndexRanges(candidateLateSellPoints);

            if (Logger.IsEnabled(LogLevel.Trace))
            {
                Logger.LogTrace("AnalysisIntervals Early Sell Points");
                foreach (var range in earlyImplementationLists)
                    Logger.LogTrace("Early Ranges: {range}", FormatForLogKeyInformation(range, Intervals));

                Logger.LogTrace("AnalysisIntervals Late Sell Points");
                foreach (var range in lateImplementationLists)
                    Logger.LogTrace("Late Ranges: {range}", FormatForLogKeyInformation(range, Intervals));
            }

            return EvaluateForExport(earlyImplementationLists, lateImplementationLists);
        }

        private EnergySaleInterval[] EvaluateForExport(
            List<PriceIndexRange> earlyImplementationLists,
            List<PriceIndexRange> lateImplementationLists
        )
        {
            EnergySaleInterval[] saleIntervals = PrepareSaleIntervals();
            // Evaluate before sunrise first
            // Selling will not drop battery charge below the minimum at sunrise
            EvaluateForExport(saleIntervals, earlyImplementationLists);
            // Then evaluate after sunrise, sales after sunrise cannot impact intervals before sunrise
            EvaluateForExport(saleIntervals, lateImplementationLists);

            return saleIntervals;
        }

        private void EvaluateForExport(EnergySaleInterval[] saleIntervals,
                List<PriceIndexRange> implementationLists
        )
        {
            int index = 0;

            // Scan selling points from highest price to lowest
            // schedule selling of highest prices first
            while (index < implementationLists.Count)
            {
                SellOnePrice(
                    saleIntervals,
                    implementationLists[index]
                );
                index++;
            }
        }

        private EnergySaleInterval[] PrepareSaleIntervals()
        {
            EnergySaleInterval[] saleIntervals = new EnergySaleInterval[
                SettingsAnalysis.IntervalCount
            ];
            for (int i = 0; i < SettingsAnalysis.IntervalCount; i++)
                saleIntervals[i] = new EnergySaleInterval(BuySellStrategy_Core.Intervals[i]);
            return saleIntervals;
        }

        private void SellOnePrice(EnergySaleInterval[] saleIntervals, PriceIndexRange range)
        {
            // The increments reduce the number of modbus writes required to maintain an appropriate selling power
            double minIntervalChargeDrop = BuySellStrategy_Core.IntervalEnergyFromPower(SettingsInverter.SellingStepPower);
            foreach (IndexRange indexRange in range.IndexRanges)
            {
                // Find the charge allowed on intervals beyond this interval
                double maxExportAllowed;
                bool reduceBatCharge;
                (maxExportAllowed, reduceBatCharge) = FindMaxChargeDropAllowed(saleIntervals, indexRange);
                if (maxExportAllowed < 0.0)
                    maxExportAllowed = 0.0;
                // distribute the allowed drop across all intervals in the current index range
                double adjustedMaxExportAllowed = maxExportAllowed / indexRange.PricePoints.Count;
                int count = indexRange.PricePoints.Count;
                while (adjustedMaxExportAllowed < minIntervalChargeDrop)
                {
                    if (--count == 0)
                    {
                        adjustedMaxExportAllowed = 0.0;
                        break;
                    }
                    adjustedMaxExportAllowed = maxExportAllowed / count;
                }

                for (int i = 0; i < count; i++)
                {
                    // Sell each interval in the range limited to the allowed battery charge drop
                    SellOnePriceInterval(saleIntervals, adjustedMaxExportAllowed, indexRange.PricePoints[i], reduceBatCharge);
                }
            }
        }

        private void SellOnePriceInterval(EnergySaleInterval[] saleIntervals, double maxChargeDropAllowed_kWh, PricePoint pricePoint, bool reduceBatCharge)
        {
            // max allowed export energy for a single interval
            double maxGridIntervalExport_kWh = BuySellStrategy_Core.IntervalEnergyFromPower(SettingsInverter.MaxGridExport);

            EnergySaleInterval interval = saleIntervals[pricePoint.Index];

            /*
            if (reduceBatCharge)
            {
                double solarCharge_kWh = IntervalEnergyFromPower(interval.SolarToCharge_W);
                double solarChargeDrop_kWh;
                if (solarCharge_kWh > maxChargeDropAllowed_kWh)
                    solarChargeDrop_kWh = maxChargeDropAllowed_kWh;
                else
                    solarChargeDrop_kWh = solarCharge_kWh;
                interval.SolarToCharge_W = ApplyChargeDropAllowed(interval, solarChargeDrop_kWh);  
            }
            */
            interval.Sold = true;
            double batteryCharge_kWh = interval.BatteryEndCharge_kWh;
            double minBatteryCharge_kWh = interval.MinBatteryCharge_kWh;
            double solarAvailableForSale_kWh = BuySellStrategy_Core.IntervalEnergyFromPower(interval.SolarAvailableForSale_W);

            // allowed max energy drop in this interval
            double batteryAvailable_kWh = batteryCharge_kWh - minBatteryCharge_kWh;
            if (batteryAvailable_kWh < 0.0)
                batteryAvailable_kWh = 0.0;
            double batteryAvailable_W = BuySellStrategy_Core.IntervalPowerFromEnergy(batteryAvailable_kWh);

            // Add in the available solar for sale
            double availableForSale_kWh = solarAvailableForSale_kWh + batteryAvailable_kWh;

            double energyRequired_kWh;
            double energyToSell_kWh;
            double solarSell_kWh;
            double batterySell_kWh;

            if (availableForSale_kWh <= 0.0)
                return;
            else
            {
                energyRequired_kWh = availableForSale_kWh;

                // calc energy to sell limited by interval max export limit
                if (energyRequired_kWh > maxGridIntervalExport_kWh)
                    energyToSell_kWh = maxGridIntervalExport_kWh;
                else
                    energyToSell_kWh = energyRequired_kWh;

                // Allocate solar first then battery
                if (solarAvailableForSale_kWh >= energyToSell_kWh)
                {
                    solarSell_kWh = energyToSell_kWh;
                    batterySell_kWh = 0.0;
                }
                else
                {
                    solarSell_kWh = solarAvailableForSale_kWh;
                    batterySell_kWh = energyToSell_kWh - solarAvailableForSale_kWh;
                }

                if (batterySell_kWh > batteryAvailable_kWh)
                    batterySell_kWh = batteryAvailable_kWh;
            }

            var batterySellPower = BuySellStrategy_Core.IntervalPowerFromEnergy(batterySell_kWh);
            var solarSellPower = BuySellStrategy_Core.IntervalPowerFromEnergy(solarSell_kWh);

            interval.SolarToCharge_W += solarSellPower;
            batterySellPower += solarSellPower;
            // Deye inverters do not export from battery at less than 500 watts
            // TOU settings power restriction
            if (batterySellPower < SettingsInverter.SellingStepPower / 2)
            {
                interval.BatteryToGrid_W = 0.0;
                return;
            }

            batterySell_kWh += solarSell_kWh;
            ApplyBatterySell(interval, (batterySell_kWh > maxChargeDropAllowed_kWh) ? maxChargeDropAllowed_kWh : batterySell_kWh);

            AdjustStartEndCharge(
                saleIntervals,
                pricePoint.Index + 1,
                interval.BatteryEndCharge_kWh
            );
        }

        protected void AdjustStartEndCharge(
            EnergySaleInterval[] saleIntervals,
            int startIndex,
            double newStartCharge
        )
        {
            double startCharge = newStartCharge;
            for (int i = startIndex; i < saleIntervals.Length; i++)
            {
                startCharge = saleIntervals[i]
                    .AdjustStartEndCharge(startCharge, SettingsInverter);
            }
        }

        protected string FormatForLogKeyInformation(PriceIndexRange indexRange, EnergyInterval[] intervals)
        {
            string str = $"Price: {indexRange.Price}\u00A2 :";
            foreach (var range in indexRange.IndexRanges)
            {
                str += $" [{intervals[range.StartIndex].IntervalTime - DateTime.Today}, {intervals[range.EndIndex].IntervalTime - DateTime.Today + TimeSpan.FromMinutes(5)}]";
            }
            return str;
        }



        // Find the charge drop allowed on intervals beyond this interval
        // Reducing the charge at the start interval is limited by the impact on following intervals
        // If the start interval is before sunrise, Scan forward from the specified interval until sunrise 
        // If the start interval is after sunrise, scan forward to the end interval
        protected (double chargeDrop, bool reduceBatCharge) FindMaxChargeDropAllowed(EnergySaleInterval[] saleIntervals, IndexRange indexRange)
        {
            int index = indexRange.EndIndex + 1;
            int? lastIntervalAtFullCharge = FindLastIntervalAtFulCharge(saleIntervals, index);
            //double chargeDropRequested_kWh = FindChargeDropRequested(saleIntervals, indexRange);
            double recoveredFromAvailable_kWh = 0.0;
            
   
            double maxChargeDropAllowed = double.MaxValue;
            int endIndex;
            if ((indexRange.EndIndex + 1) < BuySellStrategy_Core.SunriseIndex)
                endIndex = SunriseIndex;
            else
                endIndex = saleIntervals.Length - 1;

            while (index <= endIndex)
            {
                bool intervalAtFullCharge = saleIntervals[index].BatteryEndCharge_kWh >= SettingsInverter.Capacity;
                double availableFromSolar_kWh = BuySellStrategy_Core.IntervalEnergyFromPower(Intervals[index].SolarAvailable_W);
                if (intervalAtFullCharge)
                {
                    recoveredFromAvailable_kWh += availableFromSolar_kWh;
                }
                if (lastIntervalAtFullCharge.HasValue && indexRange.EndIndex < lastIntervalAtFullCharge.Value)
                    return (recoveredFromAvailable_kWh, true);

                double chargeDropAllowed = saleIntervals[index].BatteryEndCharge_kWh - Intervals[index].MinBatteryCharge_kWh;
                
                // Note that available solar can absorb a drop on following intervals
                //chargeDropAllowed += availableFromSolar_kWh;
                if (chargeDropAllowed < maxChargeDropAllowed)
                {
                    maxChargeDropAllowed = chargeDropAllowed;
                }
                index++;
            }
            return (maxChargeDropAllowed, false);
        }

        protected double FindChargeDropRequested(EnergySaleInterval[] saleIntervals, IndexRange indexRange)
        {
            double chargePowerDropRequested = double.MaxValue;

            for(int i = indexRange.StartIndex; i <= indexRange.EndIndex; i++)
            {
                double solarToCharge = saleIntervals[i].SolarToCharge_W;
                //double solarAvailable = saleIntervals[i].SolarAvailable_W;
                //double solarToGrid = saleIntervals[i].SolarToGrid_W;

                if (solarToCharge < chargePowerDropRequested)
                    chargePowerDropRequested = solarToCharge;
            }
            return BuySellStrategy_Core.IntervalEnergyFromPower(chargePowerDropRequested) * indexRange.PricePoints.Count;
        }

        protected int? FindLastIntervalAtFulCharge(EnergySaleInterval[] saleIntervals, int startIndex)
        {
            int? lastInterval = null;
            for(int i = startIndex; i < saleIntervals.Length; i++)
            {
                if (i > SunriseIndex)
                    break;
                if (saleIntervals[i].BatteryEndCharge_kWh >= SettingsInverter.Capacity)
                    lastInterval = i;
            }
            return lastInterval;
        }

        // Scan all EnergyIntervals and calculate the minimum allowable battry charge in each interval
        // Selling operations on any interval are not allowed to cause any of the subsequent intervals to drop
        // below the limit calculated for that interval
        internal void CalcMinIntervalBatCharge(
            EnergyInterval[] intervals,
            double minSellCapacity,
            double capacity,
            int sunriseIndex
        )
        {
            if (Logger.IsEnabled(LogLevel.Trace))
                Logger.LogTrace("AnalysisIntervals.CalcMinIntervalBatCharge intervals Length: {length} sunriseIndex: {sunriseIndex}"
                    , intervals.Length, sunriseIndex);

            // Min energy level is normally near sunrise
            // Start with min set to the specified minimum at sunrise and calculate backwards to midnight
            // then from midnight tomorrow back to sunrise
            double prevEnergy = minSellCapacity;
            // step back from sunrise adjusting the Min Charge Level
            // by the predicted load and solar in each interval
            for (int i = sunriseIndex; i >= 0; i--)
                prevEnergy = MinIntervalBatCharge(intervals[i], minSellCapacity, capacity, prevEnergy);

            // step back from end of day (next 24h)
            // adjusting the Min Charge Level by the predicted load and solar in each interval
            for (int i = intervals.Length - 1; i > sunriseIndex; i--)
                prevEnergy = MinIntervalBatCharge(intervals[i], minSellCapacity, capacity, prevEnergy);
        }

        // Note - battery energy consumed in the interval is added to MinBatteryCharge
        // to reflect the stored energy required in that interval
        private double MinIntervalBatCharge(
            EnergyInterval interval,
            double minSellCapacity,
            double capacity,
            double prevEnergy
        )
        {
            double batteryDemandEnergy = BuySellStrategy_Core.IntervalEnergyFromPower(interval.TotalLoad_W - interval.InitialSolarAvailable_W);
            prevEnergy = prevEnergy + batteryDemandEnergy;

            // Note prevEnergy will reduce if there is solar available in excess of load
            // It will increase when load exceeds available solar
            // Enforce that prevEnergy cannot drop below the set minimum battery charge
            if ((prevEnergy) < minSellCapacity)
                interval.MinBatteryCharge_kWh = minSellCapacity;
            // also ensure prevEnergy does not exceed battery capacity
            else if (prevEnergy > capacity)
                interval.MinBatteryCharge_kWh = capacity;
            else
                interval.MinBatteryCharge_kWh = prevEnergy;
            return interval.MinBatteryCharge_kWh;
        }

        
        public static (DateTime sunrise, DateTime sunset) GetSunriseSunset(SettingsCoordinates coordinates)
        {
            return Coordinates.SunriseSunsetDateTimes(coordinates, DateTime.Now);
        }

        // Enforce specified max export rate and not sell to below hard minimum bat charge
        // Applies allowed drop to grid export and returns the allowed extra sell power
        protected double ApplyBatterySell(EnergySaleInterval interval, double batSellRequested_kWh)
        {
            // Absolute max allowed
            double batSellAvailable_kWh = interval.BatteryEndCharge_kWh - interval.MinBatteryCharge_kWh;
            if (batSellAvailable_kWh <= 0.0)
                return 0.0;

            if (batSellRequested_kWh < batSellAvailable_kWh)
                batSellAvailable_kWh = batSellRequested_kWh;

            double exportPower_W = interval.BatteryToGrid_W + BuySellStrategy_Core.IntervalPowerFromEnergy(batSellAvailable_kWh);
            if (exportPower_W > BuySellStrategy_Core.SettingsInverter.MaxChargeRate)
                exportPower_W = BuySellStrategy_Core.SettingsInverter.MaxChargeRate;

            interval.BatteryToGrid_W = exportPower_W;
            return exportPower_W;
        }
    }
}