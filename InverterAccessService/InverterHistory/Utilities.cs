using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace InverterAccessService.InverterHistory
{
    public record struct IntervalDateTime
    {
        public DateTime DateTime { get; init; }
        public IntervalType IntervalType { get; init; }
        public IntervalDateTime(DateTime actualDateTime, IntervalType intervalType)
        {
            DateTime = AlignDateTime(actualDateTime, intervalType);
            IntervalType = intervalType;
        }

        public int GetInterval(DateTime startDateTime)
        {
            if (startDateTime > this.DateTime)
                throw new Exception("GetInterval - startDateTime is after interval DateTime");
            TimeSpan offset = this.DateTime - startDateTime;
            switch (IntervalType)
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
                    throw new Exception("GetInterval - unknown IntervalType: " + IntervalType.ToString());
            }
        }

        public int GetInterval(TimeSpan startTime)
        {
            if (startTime > TimeSpan.FromDays(1))
                throw new Exception("GetInterval - startTime is > 24 hours");
            TimeSpan offset = startTime - this.DateTime.TimeOfDay;
            switch (IntervalType)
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
                    throw new Exception("GetInterval - unknown IntervalType: " + IntervalType.ToString());
            }
        }

        public int GetIntervalOffset(IntervalDateTime otherDateTime)
        {
            if (otherDateTime.IntervalType != this.IntervalType)
                throw new Exception("GetIntervalOffset - IntervalTypes do not match");
            TimeSpan offset = otherDateTime.DateTime - this.DateTime;
            switch (IntervalType)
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
                    throw new Exception("GetIntervalOffset - unknown IntervalType: " + IntervalType.ToString());
            }
        }

        public DateTime GetIntervalStartTime(int interval)
        {
            switch (IntervalType)
            {
                case IntervalType.TenSecond:
                    return DateTime.AddSeconds(interval * 10);
                case IntervalType.Minute:
                    return DateTime.AddMinutes(interval);
                case IntervalType.FiveMinute:
                    return DateTime.AddMinutes(interval * 5);
                case IntervalType.Hour:
                    return DateTime.AddHours(interval);
                case IntervalType.Day:
                    return DateTime.AddDays(interval);
                default:
                    throw new Exception("GetIntervalStartTime - unknown IntervalType: " + IntervalType.ToString());
            }
        }

        public static DateTime AlignDateTime(DateTime dateTime, IntervalType intervalType)
        {
            DateTime date = dateTime.Date;
            int secondsIntoDay = (int)dateTime.TimeOfDay.TotalSeconds;
            int intervalInSeconds = intervalType.ToSeconds();          
            TimeSpan timeOfDay = TimeSpan.FromSeconds((secondsIntoDay / intervalInSeconds) * intervalInSeconds);
            return date.Add(timeOfDay);
        }
    }
}
