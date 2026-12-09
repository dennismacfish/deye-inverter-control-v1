using Settings;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using TaranisInterfaces;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace InverterAccessService.InverterHistory
{
    public abstract record class ReadingIntervals_Base<TInterval> where TInterval : ReadingInterval_Base<TInterval>
    {
        private IInverterType? inverterType = null;
        [JsonIgnore]
        public IInverterType InverterType 
        {
            get
            {
                if (inverterType is null)
                    throw new Exception(nameof(ReadingIntervals_Base<TInterval>) + " - InverterType is null");
                return inverterType;
            }
            init
            {
                inverterType = value;
            }
        }
        public IntervalType IntervalType { get; set; }
        public IntervalDateTime StartTime { get; set; }

        private TInterval[] _intervals;
        public TInterval[] Intervals 
        { 
            get
            {
                return _intervals;
            }
            set
            {
                _intervals = value;
                IntervalCount = _intervals.Length;
                // ensure the intervals are bound to this container
                for (int i = 0; i < IntervalCount; i++)
                {
                    var interval = Intervals[i];
                    // array is only partially populated on current day
                    if (interval is not null)
                    {
                        Intervals[i].container = this;
                        Intervals[i].index = i;
                    }
                }
            }

        }
        public int IntervalCount { get; set; }
        [JsonIgnore]
        public bool IsConsolidation { get; protected set; }

        public ReadingIntervals_Base(IInverterType? inverterType, IntervalType intervalType, DateTime startTime, int? intervalCount)
        {
            this.inverterType = inverterType;
            IntervalType = intervalType;
            StartTime = new IntervalDateTime(startTime, intervalType);

            TimeSpan startOffset = startTime - startTime.Date;
            int offsetSeconds = (int)startOffset.TotalSeconds;

            if (intervalCount is null)
            {
                switch (intervalType)
                {
                    case IntervalType.TenSecond:
                        IntervalCount = 1440 * 6; // 10 sec periods in a day
                        IntervalCount -= offsetSeconds / 10;
                        break;
                    case IntervalType.Minute:
                        IntervalCount = 1440; // minutes in a day
                        IntervalCount -= offsetSeconds / 60;
                        break;
                    case IntervalType.FiveMinute:
                        IntervalCount = 288; // 5 minute intervals in a day
                        IntervalCount -= offsetSeconds / 300;
                        break;
                    case IntervalType.Hour:
                        IntervalCount = 24; // hours in a day
                        IntervalCount -= offsetSeconds / 3600;
                        break;
                    case IntervalType.Day:
                        IntervalCount = 31; // max days in a month
                        break;
                    default:
                        throw new Exception("ReadingIntervals constructor - unknown IntervalType: " + intervalType.ToString());
                }
            }
            else
            {
                IntervalCount = (int)intervalCount;
            }
        }

        public ReadingIntervals_Base()
        {

        }

        public DateTime EndTime
        {
            get
            {
                DateTime endTime = StartTime.DateTime;
                switch (IntervalType)
                {
                    case IntervalType.TenSecond:
                        return endTime.AddSeconds(IntervalCount * 10);
                    case IntervalType.Minute:
                        return endTime.AddMinutes(IntervalCount);
                    case IntervalType.FiveMinute:
                        return endTime.AddMinutes(IntervalCount * 5);
                    case IntervalType.Hour:
                        return endTime.AddHours(IntervalCount);
                    case IntervalType.Day:
                        return endTime.AddDays(IntervalCount);
                    default:
                        throw new Exception("ReadingIntervals.EndTime found unknown IntervakType: " + IntervalType.ToString());
                }
            }
        }

        public ReadingIntervals_Base<TInterval> CreateCopy()
        {
            ReadingIntervals_Base<TInterval> copy = (ReadingIntervals_Base<TInterval>)this.MemberwiseClone();
            copy.Intervals = new TInterval[IntervalCount];
            for (int i = 0; i < IntervalCount; i++)
            {
                if (Intervals[i] is not null)
                {
                    copy.Intervals[i] = Intervals[i].CreateCopy();
                    copy.Intervals[i].container = copy;
                }
            }
            return copy;
        }

        public int CalcIntervalNumber(DateTime time)
        {
            if (time > EndTime)
                throw new Exception("time too late");
            return CalcIntervalNumberForDateTime(time, StartTime.DateTime, IntervalType);
        }

        public static int CalcIntervalNumberForDateTime(DateTime time, DateTime intervalStartTime, IntervalType intervalType)
        {
            if (time < intervalStartTime)
                throw new Exception("time too early");
            
            TimeSpan offset = time - intervalStartTime;
            switch (intervalType)
            {
                case IntervalType.TenSecond:
                    return (int)offset.TotalSeconds / 10;
                case IntervalType.Minute:
                    return (int)offset.TotalMinutes;
                case IntervalType.FiveMinute:
                    return ((int)offset.TotalMinutes) / 5;
                case IntervalType.Hour:
                    return (int)offset.TotalHours;
                case IntervalType.Day:
                    return (int)offset.TotalDays;
                default:
                    throw new Exception("CalcIntervalNumber - unknown IntervalType: " + intervalType.ToString());
            }
        }

        public static int DateRangeToIntervalCount(DateTime start, DateTime end, IntervalType intervalType)
        {
            int intervalSeconds = intervalType.ToSeconds();
            TimeSpan diff = end - start;
            if (diff.TotalSeconds < intervalSeconds)
                throw new Exception("DateRangeToIntervalCount - Date diff must be at least 1 interval");
            return (((int)diff.TotalSeconds) / intervalSeconds) + 1;
        }

        public static void ResetStartTime(ReadingIntervals_Base<TInterval> readings, DateTime newStartTime)
        {
            // Calculate the pseudo time based on the new start time and the original date of the readings
            // Required for correct operation of IntervalDateTime.GetInterval
            DateTime pseudoTime = readings.StartTime.DateTime.Date + newStartTime.TimeOfDay;
            IntervalDateTime pseudoIntervalTime = new IntervalDateTime(pseudoTime, readings.IntervalType); 
            // obtain the index of the new start interval
            int startInterval = pseudoIntervalTime.GetInterval(readings.StartTime.DateTime);

            DateTime startIntervalTime = readings.StartTime.GetIntervalStartTime(startInterval);

            // Current interval has changed - shift / rorate required
            if (startInterval > 0)
            {

                TInterval[] readingsArray = new TInterval[readings.IntervalCount];
                int j = startInterval;
                for (int i = 0; i < readings.IntervalCount; i++)
                {
                    readingsArray[i] = readings.Intervals[j++];
                    readingsArray[i].index = i;
                    if (j >= readings.Intervals.Length)
                        j = 0;
                }
                readings.Intervals = readingsArray;
            }
            readings.StartTime = new IntervalDateTime(newStartTime.Date + startIntervalTime.TimeOfDay, readings.IntervalType);            
        }
    }  
}
