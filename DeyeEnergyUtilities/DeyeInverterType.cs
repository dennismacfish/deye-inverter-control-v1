using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using InverterModel;

namespace DeyeEnergyUtilities
{
    public class DeyeInverterType : IInverterType
    {
        public static readonly DeyeInverterType[] KnownInverters = new DeyeInverterType[1];

        static DeyeInverterType()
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

            KnownInverters[0] = new DeyeInverterType("SUN-10K-SG02LP1-AU-AM3", 13000, 10000.0f, 3, powerMeasures, energyMeasures);
        }

        public string InverterModel {  get; private set; }
        public string Manufacturer { get; }
        public ushort MaxPVPower {  get; private set; }
        public float MaxGridPower { get; private set; }
        public int StringCount { get; private set; }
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
            PowerMeasures = powerMeasures;
            EnergyMeasures = energyMeasures;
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
