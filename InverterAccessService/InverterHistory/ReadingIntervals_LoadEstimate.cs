using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using Settings;

namespace InverterAccessService.InverterHistory
{
    public record class ReadingIntervals_LoadEstimate : ReadingIntervals_Base<ReadingInterval_LoadEstimate>
    {
        public ReadingIntervals_LoadEstimate(IntervalType intervalType, DateTime startTime, int? intervals = null, IInverterType? inverterType = null) : base(inverterType, intervalType, startTime, intervals)
        {
            Intervals = new ReadingInterval_LoadEstimate[IntervalCount];
            for (int i = 0; i < IntervalCount; i++)
                Intervals[i] = new ReadingInterval_LoadEstimate(this, i);
        }
    }
}
