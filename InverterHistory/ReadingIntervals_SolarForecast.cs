using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace InverterHistory
{
    public record class ReadingIntervals_SolarForecast : ReadingIntervals_Base<ReadingInterval_SolarForecast>
    {
        public ReadingIntervals_SolarForecast(IInverterType inverterType, IntervalType intervalType, DateTime startTime, int? intervals = null) : base(intervalType, startTime, intervals)
        {
            Intervals = new ReadingInterval_SolarForecast[IntervalCount];
            for (int i = 0; i < IntervalCount; i++)
                Intervals[i] = new ReadingInterval_SolarForecast(inverterType.StringCount, i);
        }
    }
}
