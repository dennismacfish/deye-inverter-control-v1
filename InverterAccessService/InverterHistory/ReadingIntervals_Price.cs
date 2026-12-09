using System;
using System.Collections.Generic;
using System.Text;

using JsonArchiveManagement;
using TaranisInterfaces;
using Settings;

namespace InverterAccessService.InverterHistory
{
    public record class ReadingIntervals_Price : ReadingIntervals_Base<ReadingInterval_Price>
    {
        
        public ReadingIntervals_Price(IntervalType intervalType, DateTime startTime, int? intervals = null, IInverterType? inverterType = null) : base(inverterType, intervalType, startTime, intervals)
        {
            Intervals = new ReadingInterval_Price[IntervalCount];
            for (int i = 0; i < IntervalCount; i++)
                Intervals[i] = new ReadingInterval_Price(this, i);
        }

        public ReadingIntervals_Price()
        {

        }

        public ReadingInterval_Price GetReadingsAt(DateTime time)
        {
            return Intervals[CalcIntervalNumber(time)];
        }

        public ReadingInterval_Price GetReadingsAt(int interval)
        {
            return Intervals[interval];
        }

        public static ReadingIntervals_Price? GetDayPricesFromZip(DateTime date)
        {
            JsonArchiveManager archiveManager = new JsonArchiveManager("RecentHistory", null, "Day_Prices_" + date.ToString("yyyy-MM-dd"));
            List<ArchiveEntry>? fromFile = archiveManager.RestoreFromArchiven("Amber", null, typeof(ReadingIntervals_Price));

            if (fromFile is not null)
            {
                //var records = new ReadingIntervals_Price(TaranisInterfaces.IntervalType.FiveMinute, date);
                ReadingIntervals_Price? rec = (ReadingIntervals_Price)fromFile[0].Data;
                //records.Intervals = rec.PriceRecords;
                return rec;
            }

            return null;
        }
    }

}
