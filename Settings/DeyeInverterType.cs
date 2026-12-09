using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;


namespace Settings
{
    public class DeyeInverterType : IInverterType
    {
        public static void LoadDeyeInverterTypes()
        {
            PowerMeasureType[] powerMeasures = new PowerMeasureType[]
            {
                PowerMeasureType.GridPower,
                PowerMeasureType.BatteryPower,
                PowerMeasureType.UPSPower,
                PowerMeasureType.InternalPower
            };

            EnergyMeasureType[] energyMeasures = new EnergyMeasureType[]
            {
                EnergyMeasureType.DayChg,
                EnergyMeasureType.DayDisChg,
                EnergyMeasureType.DayImport,
                EnergyMeasureType.DayExport,
                EnergyMeasureType.DayProd,
                EnergyMeasureType.DayLoad
            };

            Settings.InverterTypes.RegisterInverterType(new DeyeInverterType("SUN-10K-SG02LP1-AU-AM3", 13000, 10000.0f, 3, powerMeasures, energyMeasures));
        }

        public string InverterModel {  get; init; }
        public string Manufacturer { get; init; }
        public ushort MaxPVPower {  get; init; }
        public float MaxGridPower { get; init; }
        public int StringCount { get; init; }
        public int PowerCount { get { return PowerMeasures.Length; } }
        public int EnergyCount { get { return EnergyMeasures.Length; } }
        public PowerMeasureType[] PowerMeasures { get; private set; }
        public EnergyMeasureType[] EnergyMeasures { get; private set; }


        private DeyeInverterType(string inverterModel, ushort maxPVPower, float maxGridPower, 
            int stringCount, PowerMeasureType[] powerMeasures, EnergyMeasureType[] energyMeasures)
        {
            InverterModel = inverterModel;
            Manufacturer = "Deye";
            MaxPVPower = maxPVPower;
            MaxGridPower = maxGridPower;
            StringCount = stringCount;
            PowerMeasures = (PowerMeasureType[])powerMeasures.Clone();
            EnergyMeasures = (EnergyMeasureType[])energyMeasures.Clone();
        }

        public int GetEnergyIndex(EnergyMeasureType energyMeasureType)
        {
            return EnergyMeasures.IndexOf(energyMeasureType);
        }

        public int GetPowerIndex(PowerMeasureType powerMeasureType)
        {
            return PowerMeasures.IndexOf(powerMeasureType);
        }
    }
}
