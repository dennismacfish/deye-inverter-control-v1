using System.ComponentModel;



namespace TaranisInterfaces
{
    public interface IInverterType
    {
        public string InverterModel { get; }
        public string Manufacturer { get; }
        public ushort MaxPVPower { get; }
        public float MaxGridPower { get; }
        public int StringCount { get; }
        public int PowerCount { get; }
        public int EnergyCount { get; }
        public PowerMeasureType[] PowerMeasures { get; }
        public int GetEnergyIndex(EnergyMeasureType energyMeasureType);
        public int GetPowerIndex(PowerMeasureType powerMeasureType);
    }

    /*
    public interface IInverterReadingCore
    {
        double? GridPower { get; }
        double? LoadUPSPower { get; }
        ushort? PV1Power { get; }
        ushort? PV2Power { get; }
        ushort? PV3Power { get; }
        ulong? PVTotalPower { get; }
        double DayImport { get; }
        double DayExport { get; }
        double DayCharge { get; }
        double DayDischarge { get; }
        double DayProduction { get; }
        double DayConsumption { get; }
        ushort InvBatV { get; }
        public short BatA { get; }
        short? InvBatPower { get; }
        ushort InvSOC { get; }
        public float CurrentSolarForecastFactor { get; set; }
    }
    public interface IInverterReading : IInverterReadingCore, INotifyPropertyChanged
    {
        void CopyFrom(IInverterReading other);
        void CopyFrom(IInverterPowerReading powerReading);
        void CopyFrom(IInverterEnergyReading energyReading);
    }

    public interface IInverterPowerReading
    {
        double? GridPower { get; }
        double? InverterUPSPower { get; }
        double? LoadUPSPower { get; }
        ushort? PV1Power { get; }
        ushort? PV2Power { get; }
        ushort? PV3Power { get; }
        short? InvBatPower { get; }
        public float CurrentSolarForecastFactor { get;  }
    }

    public interface IInverterEnergyReading
    {
        double DayProduction { get; }
        double DayImport { get; }
        double DayExport { get; }
        double DayCharge { get; }
        double DayDischarge { get; }
        double DayConsumption { get; }
        ushort InvBatV { get; }
        short BatA { get; }
        ushort InvSOC { get; }
    }

    public interface IInverterEnergyPowerReading : IInverterPowerReading, IInverterEnergyReading
    {
        DateTime ReadingTime { get; }
    }
    */
}

    