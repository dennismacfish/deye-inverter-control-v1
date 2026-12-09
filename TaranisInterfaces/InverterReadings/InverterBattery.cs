using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using TaranisInterfaces.InverterReadings;

namespace TaranisInterfaces.InverterReadings
{
    public record class InverterBatteryReading 
    {
        public ushort BatV { get; set; }
        public short BatA { get; set; }
    }

    public record class InverterBatteryConfig 
    {
        public ushort? BatShutdownSOC { get; set; }
        public ushort? BatRestartSOC { get; set; }
        public ushort? BatLowSOC { get; set; }
        public ushort? GridChargeSOC { get; set; }
        public bool? GridChargeEnable { get; set; }
    }
}
