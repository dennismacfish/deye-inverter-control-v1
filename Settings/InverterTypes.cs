using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace Settings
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

    public class InverterTypes
    {
        private static readonly List<IInverterType> _knownInverters = new List<IInverterType>();

        public static IInverterType GetInverterType(string manufacturer, string inverterModel)
        {
            foreach (var inverter in _knownInverters)
            {
                if (inverter.InverterModel == inverterModel && inverter.Manufacturer == manufacturer)
                    return inverter;
            }
            throw new Exception("Unknown inverter - Make: " + manufacturer + "    - Model: " + inverterModel);
        }

        public static void RegisterInverterType(IInverterType inverterType)
        {
            _knownInverters.Add(inverterType);
        }
    }
}
