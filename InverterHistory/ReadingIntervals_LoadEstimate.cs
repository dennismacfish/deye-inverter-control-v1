using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace InverterHistory
{
    public record class ReadingIntervals_LoadEstimate : ReadingIntervals_Base<ReadingInterval_LoadEstimate>
    {
        public ReadingIntervals_LoadEstimate(IInverterType inverterType, IntervalType intervalType, DateTime startTime, int? intervals = null) : base(intervalType, startTime, intervals)
        {
            Intervals = new ReadingInterval_LoadEstimate[IntervalCount];
            for (int i = 0; i < IntervalCount; i++)
                Intervals[i] = new ReadingInterval_LoadEstimate(this, i);
        }
    }
}
