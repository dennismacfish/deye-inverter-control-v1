using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using Microsoft.VisualBasic;
using TaranisInterfaces;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace InverterAccessService.InverterHistory
{
    public class ReadingConsolidation_Inverter 
    {
        // Reduce the resolution of a reading
        public void ConsolidateReadings(ReadingIntervals_Inverter readingsOut, ReadingIntervals_Inverter readings, IntervalType targetIntervalType) 
        {
            if (targetIntervalType < readings.IntervalType)
                throw new Exception("Attempt to consolidate " + readings.IntervalType.ToString() + " to " + targetIntervalType.ToString());
            
            int currentInterval = 0;
            List<ReadingInterval_Inverter> readingsToConsolidate = new List<ReadingInterval_Inverter>();
            for (int i = 0; i < readings.Intervals.Length; i++)
            {
                try
                {
                    DateTime inputTime = readings.StartTime.GetIntervalStartTime(i);
                    IntervalDateTime outTime = new IntervalDateTime(inputTime, readingsOut.IntervalType);
                    int outInterval = outTime.GetInterval(readingsOut.StartTime.DateTime);
                    if (outInterval == currentInterval)
                    {
                        // build a collection of readings that will consolidate to a single reading
                        readingsToConsolidate.Add(readings.Intervals[i]);
                    }
                    else
                    {
                        // consolidate selected readings into a single time interval
                        var outReading = readingsOut.Intervals[currentInterval];
                        ConsolidateToOneInterval(readingsToConsolidate, outReading, readingsOut.IsConsolidation);
                        // clear the list and add the firest entry for the next interval
                        readingsToConsolidate.Clear();
                        readingsToConsolidate.Add(readings.Intervals[i]);
                        currentInterval = outInterval;
                    }
                }
                catch (Exception ex) 
                {
                    throw ex;
                }
            }
            if (readingsToConsolidate.Count > 0)
            {
                // consolidate the final interval
                var outReading = readingsOut.Intervals[currentInterval];
                ConsolidateToOneInterval(readingsToConsolidate, outReading, readingsOut.IsConsolidation);
            }
        }

        public ReadingIntervals_Inverter ConsolidateReadings(ReadingIntervals_Inverter readings, IntervalType targetIntervalType)
        {
            if (targetIntervalType <= readings.IntervalType)
                throw new Exception("Attempt to consolidate " + targetIntervalType.ToString() + " to " + targetIntervalType.ToString());
            // Create the empty consolidation
            ReadingIntervals_Inverter readingsOut = readings.PrepareTargetForConsolidation(readings.InverterType, targetIntervalType);

            ConsolidateReadings(readingsOut, readings, targetIntervalType);

            return readingsOut;
        }

        private void ConsolidateToOneInterval(List<ReadingInterval_Inverter> readingsToConsolidate, 
            ReadingInterval_Inverter outReading, bool isConsolidation)
        {
            foreach (var reading in readingsToConsolidate)
            {
                ConsolidateOneReading(reading, outReading, isConsolidation);
            }

            // finalize the average calcs
            if (isConsolidation)
            {
                for (int i = 0; i < outReading.PVStringReadings.Length; i++)
                {
                    IPVPowerConsolidationReading outReadingCons = outReading.GetPVConsolidation(i);
                    outReadingCons.AvgReading /= ((ulong)readingsToConsolidate.Count);
                }
                for (int i = 0; i < outReading.PowerReadings.Length; i++)
                {
                    IPowerConsolidationReading outReadingCons = outReading.GetPowerConsolidation(i);
                    outReadingCons.AvgReading /= readingsToConsolidate.Count;
                }
            }
            outReading.HasValues = true;
        }

        private void ConsolidateOneReading(ReadingInterval_Inverter inReading, ReadingInterval_Inverter outReading, bool isConsolidation)
        { 
            for (int i = 0; i < inReading.PVStringReadings.Length; i++)
            {
                ushort val = inReading.PVStringReadings[i].Reading;
                // store the last reading in the interval
                outReading.PVStringReadings[i].Reading = val;

                if (isConsolidation)
                {
                    IPVPowerConsolidationReading outReadingCons = outReading.GetPVConsolidation(i);
                    // sum the values for final average calc
                    outReadingCons.AvgReading += val;
                    if (val > outReadingCons.MaxReading)
                    {
                        outReadingCons.MaxReading = val;
                    }
                    if (val < outReadingCons.MinReading)
                    {
                        outReadingCons.MinReading = val;
                    }
                }
            }
            
            for (int i = 0; i < inReading.PowerReadings.Length; i++)
            {
                float val = inReading.PowerReadings[i].Reading;

                // store the last reading in the interval
                outReading.PowerReadings[i].Reading = val;

                if (isConsolidation)
                {
                    IPowerConsolidationReading outReadingCons = outReading.GetPowerConsolidation(i);
                    // detect min and max values             
                    outReadingCons.AvgReading += val;
                    if (val > outReadingCons.MaxReading)
                    {
                        outReadingCons.MaxReading = val;
                    }
                    if (val < outReadingCons.MinReading)
                    {
                        outReadingCons.MinReading = val;
                    }
                }
            }
            for (int i = 0; i < inReading.EnergyReadings.Length; i++)
            {
                // energy totals are cumulative for the day so just store the latest value
                outReading.EnergyReadings[i].Reading = inReading.EnergyReadings[i].Reading;
            }
            outReading.SOC = inReading.SOC;
            if (inReading.BuyPrice.HasValue)
                outReading.BuyPrice = inReading.BuyPrice;
            if (inReading.SellPrice.HasValue)
                outReading.SellPrice = inReading.SellPrice;
        }
    }
}
