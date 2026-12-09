using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using Settings;

namespace InverterAccessService.InverterHistory
{
    public record class ReadingIntervals_SolarForecast : ReadingIntervals_Base<ReadingInterval_SolarForecast>
    {
        public ReadingIntervals_SolarForecast(IntervalType intervalType, DateTime startTime, int stringCount, int? intervals = null, IInverterType? inverterType = null) : base(inverterType, intervalType, startTime, intervals)
        {
            Intervals = new ReadingInterval_SolarForecast[IntervalCount];
            for (int i = 0; i < IntervalCount; i++)
                Intervals[i] = new ReadingInterval_SolarForecast(stringCount, i);
        }
    }
}
