using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace JsonArchiveManagement
{
    public interface IJsonZipManager<TResult, TJsonType>
        where TJsonType : class
        where TResult : class
    {
        public TResult? LoadOneDayFromZip(in IJsonProvider<TResult, TJsonType> jsonProvider, DateTime date, IntervalType intervalType);
    }

    
    public interface IJsonProvider<TResult, TJsonType>
        where TJsonType : class
        where TResult : class
    {
        TResult GetEmptyResult();
    }
    
    internal class JsonZipManager<TResult, TJsonType> : IJsonZipManager<TResult, TJsonType> 
        where TResult : class
        where TJsonType : class
    {
        public TResult? LoadOneDayFromZip(in IJsonProvider<TResult, TJsonType> jsonProvider, DateTime date, IntervalType intervalType)
        {
            JsonArchiveManager archiveManager = new JsonArchiveManager("RecentHistory", null, "Day_Energy_" + date.ToString("yyyy-MM-dd"));
            List<ArchiveEntry>? archiveEntries = archiveManager.RestoreFromArchiven("Deye", "device.deviceSn", typeof(TJsonType));

            if (archiveEntries is null || archiveEntries.Count == 0)
                return null;

            TResult result = jsonProvider.GetEmptyResult();

            foreach (ArchiveEntry entry in archiveEntries)
            {
                if (entry.Data is null)
                    continue;
                //LoadMeasures(dayReadings, intervalType, (TJsonType)entry.Data);
            }

            return result; // not empty now!
        }
    }
}
