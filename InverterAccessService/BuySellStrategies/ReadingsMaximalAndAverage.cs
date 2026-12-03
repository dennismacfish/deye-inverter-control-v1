using System;
using System.Collections.Generic;
using System.Text;
using DeyeEnergyUtilities;
using InverterHistory;

namespace InverterAccessService.BuySellStrategies
{
    public static class ReadingsMaximalAndAverage
    {
        public static ReadingIntervals_SolarForecast FindMaximalPVReadings(ReadingIntervals_Inverter[] readingsList)
        {
            if (readingsList.Length == 0)
                throw new Exception("Cannot find Maximal values of an empty array");

            ReadingIntervals_SolarForecast readingsOut = new ReadingIntervals_SolarForecast(DeyeInverterType.KnownInverters[0], readingsList[0].IntervalType, readingsList[0].StartTime.DateTime);

            foreach (var readings in readingsList)
            {
                for (int i = 0; i < readings.IntervalCount; i++)
                {
                    if (readings.Intervals[i].PVPowerTotal > readingsOut.Intervals[i].PVPowerTotal)
                    {
                        for (int j = 0; j < readings.PVPowerCount; j++)
                            readingsOut.Intervals[i].PVStringReadings[j].Reading = readings.Intervals[i].PVStringReadings[j].Reading;
                    }
                    readingsOut.Intervals[i].BuyPrice = readings.Intervals[i].BuyPrice;
                    readingsOut.Intervals[i].SellPrice = readings.Intervals[i].SellPrice;
                }
            }
            return readingsOut;
        }

        public static ReadingIntervals_LoadEstimate FindAverageLoadReadings(ReadingIntervals_Inverter[] readingsList)
        {
            if (readingsList.Length == 0)
                throw new Exception("Cannot find Average values of an empty array");

            ReadingIntervals_LoadEstimate readingsOut = new ReadingIntervals_LoadEstimate(DeyeInverterType.KnownInverters[0], readingsList[0].IntervalType, readingsList[0].StartTime.DateTime);

            // step through the intervals
            for (int i = 0; i < readingsList[0].IntervalCount; i++)
            {
                // Calculate the average values of Load and EnergyLoss
                foreach (var readings in readingsList)
                {
                    readingsOut.Intervals[i].LoadAverage_W += readings.Intervals[i].LoadUPSPower;
                    double loss = readings.Intervals[i].PVPowerTotal;
                    loss += readings.Intervals[i].BatteryPower;
                    loss -= readings.Intervals[i].LoadUPSPower;
                    loss += readings.Intervals[i].GridPower;           
                    readingsOut.Intervals[i].PowerLossAverage_W += loss;
                }
                // finalise the average calc for each individual power reading
                readingsOut.Intervals[i].LoadAverage_W = Math.Round(readingsOut.Intervals[i].LoadAverage_W / ((double)readingsList.Length), 0);
                readingsOut.Intervals[i].PowerLossAverage_W = Math.Round(readingsOut.Intervals[i].PowerLossAverage_W / ((double)readingsList.Length), 0);
            }
            return readingsOut;
        }
    }
}
