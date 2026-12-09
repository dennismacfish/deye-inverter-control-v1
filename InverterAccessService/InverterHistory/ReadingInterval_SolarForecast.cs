using System;
using System.Collections.Generic;
using System.Text;

namespace InverterAccessService.InverterHistory
{
    public record class ReadingInterval_SolarForecast : ReadingInterval_Base<ReadingInterval_SolarForecast>
    {
        public PVPowerReading[] PVStringReadings;

        public ReadingInterval_SolarForecast(int pvPowerCount, int index) : base(index)
        {
            PVStringReadings = new PVPowerReading[pvPowerCount];
            for (int i = 0; i < pvPowerCount; i++)
                PVStringReadings[i] = new PVPowerReading();
        }

        public ushort PV1Power
        {
            get
            {
                if (PVStringReadings.Length == 0)
                    return 0;
                return PVStringReadings[0].Reading;
            }
            set
            {
                if (PVStringReadings.Length > 0)
                    PVStringReadings[0].Reading = value;
            }
        }

        public ushort PV2Power
        {
            get
            {
                if (PVStringReadings.Length < 2)
                    return 0;
                return PVStringReadings[1].Reading;
            }
            set
            {
                if (PVStringReadings.Length > 1)
                    PVStringReadings[1].Reading = value;
            }
        }

        public ushort PV3Power
        {
            get
            {
                if (PVStringReadings.Length < 3)
                    return 0;
                return PVStringReadings[2].Reading;
            }
            set
            {
                if (PVStringReadings.Length > 2)
                    PVStringReadings[2].Reading = value;
            }
        }

        public ushort PV4Power
        {
            get
            {
                if (PVStringReadings.Length < 4)
                    return 0;
                return PVStringReadings[3].Reading;
            }
            set
            {
                if (PVStringReadings.Length > 3)
                    PVStringReadings[3].Reading = value;
            }
        }

        public ushort PVPowerTotal
        {
            get
            {
                ushort val = 0;
                for (int i = 0; i < PVStringReadings.Length; i++)
                    val += PVStringReadings[i].Reading;
                return val;
            }
        }

        public bool SolarLimitedByPrice { get { return (SellPrice ?? 0.0) >= 0.0; } }
        public float? BuyPrice { get; set; }
        public float? SellPrice { get; set; }

        public override ReadingInterval_SolarForecast CreateCopy()
        {
            var copy = base.CreateCopy();

            copy.PVStringReadings = new PVPowerReading[PVStringReadings.Length];
            for (int i = 0; i < PVStringReadings.Length; i++)
                copy.PVStringReadings[i] = ((PVPowerReading)PVStringReadings[i]).CreateCopy();

            return copy;
        }
    }
}
