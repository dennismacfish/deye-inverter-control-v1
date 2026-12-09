using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using Settings;

namespace InverterAccessService.InverterHistory
{
    public record class ReadingIntervals_Inverter : ReadingIntervals_Base<ReadingInterval_Inverter>
    {
        public sbyte GridPowerIndex { get; init; }
        public sbyte UpsPowerIndex { get; init; }
        public sbyte LoadPowerIndex { get; init; }
        public sbyte BatteryPowerIndex { get; init; }
        public sbyte InternalPowerIndex { get; init; }

        public sbyte DayChgIndex { get; init; }
        public sbyte DayDisChgIndex { get; init; }
        public sbyte DayImportIndex { get; init; }
        public sbyte DayExportIndex { get; init; }
        public sbyte DayProdIndex { get; init; }
        public sbyte DayLoadIndex { get; init; }

        public byte PVPowerCount { get; init; }
        public byte PowerCount { get; init; }
        public byte EnergyCount { get; init; }       

        public ReadingIntervals_Inverter(IInverterType inverterType, IntervalType intervalType, DateTime startTime, int? intervals = null, bool isConsolidation = false) : base(inverterType, intervalType, startTime, intervals)
        {
            GridPowerIndex = (sbyte)inverterType.GetPowerIndex(PowerMeasureType.GridPower);
            UpsPowerIndex = (sbyte)inverterType.GetPowerIndex(PowerMeasureType.UPSPower);
            LoadPowerIndex = (sbyte)inverterType.GetPowerIndex(PowerMeasureType.LoadPower);
            BatteryPowerIndex = (sbyte)inverterType.GetPowerIndex(PowerMeasureType.BatteryPower);
            InternalPowerIndex = (sbyte)inverterType.GetPowerIndex(PowerMeasureType.InternalPower);

            DayChgIndex = (sbyte)inverterType.GetEnergyIndex(EnergyMeasureType.DayChg);
            DayDisChgIndex = (sbyte)inverterType.GetEnergyIndex(EnergyMeasureType.DayDisChg);
            DayImportIndex = (sbyte)inverterType.GetEnergyIndex(EnergyMeasureType.DayImport);
            DayExportIndex = (sbyte)inverterType.GetEnergyIndex(EnergyMeasureType.DayExport);
            DayProdIndex = (sbyte)inverterType.GetEnergyIndex(EnergyMeasureType.DayProd);
            DayLoadIndex = (sbyte)inverterType.GetEnergyIndex(EnergyMeasureType.DayLoad);

            PVPowerCount = (byte)inverterType.StringCount;
            PowerCount = (byte)inverterType.PowerCount;
            EnergyCount = (byte)inverterType.EnergyCount;
            IsConsolidation = isConsolidation;
            Intervals = new ReadingInterval_Inverter[IntervalCount];
            for (int i = 0; i < IntervalCount; i++)
                Intervals[i] = new ReadingInterval_Inverter(this, i, inverterType.StringCount, inverterType.PowerCount, inverterType.EnergyCount, isConsolidation);
        }

        public virtual ReadingInterval_Inverter GetReadingsAt(DateTime time)
        {
            return Intervals[CalcIntervalNumber(time)];
        }

        public virtual ReadingInterval_Inverter GetReadingsAt(int interval)
        {
            return Intervals[interval];
        }

        public ReadingIntervals_Inverter PrepareTargetForConsolidation(IInverterType inverterType, IntervalType intervalType)
        {
            return new ReadingIntervals_Inverter(inverterType, intervalType, StartTime.DateTime, null, true);
        }
    }
}
