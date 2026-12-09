using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using TaranisInterfaces.InverterReadings;

namespace TaranisInterfaces.InverterReadings
{
    public record class InverterPowerReading 
    {
        public double? GridPower { get; set; }
        public double? InverterUPSPower { get; set; }
        public double? LoadUPSPower 
        { 
            get
            {
                if (GridPower is null || InverterUPSPower is null)
                {
                    return null;
                }
                return GridPower + InverterUPSPower;
            }
        }
        public ushort? PV1Power { get; set; }
        public ushort? PV2Power { get; set; }
        public ushort? PV3Power { get; set; }
        public ushort? PV4Power { get; set; }
        public short? InvBatPower { get; set; }
        public float CurrentSolarForecastFactor { get; set; } = 1.0f;
    }
}
