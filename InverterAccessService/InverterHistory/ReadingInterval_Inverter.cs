using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace InverterAccessService.InverterHistory
{
    public record class ReadingInterval_Inverter : ReadingInterval_Base<ReadingInterval_Inverter>
    {
        public IPVPowerReading[] PVStringReadings;
        public IPVPowerConsolidationReading GetPVConsolidation(int index)
        {
            return (IPVPowerConsolidationReading)PVStringReadings[index];
        }
        public IPowerReading[] PowerReadings;
        public IPowerConsolidationReading GetPowerConsolidation(int index)
        {
            return (IPowerConsolidationReading)PowerReadings[index];
        }
        public IPowerReading[] EnergyReadings;
        public ushort SOC { get; set; }
        public bool HasValues { get; set; } = false;

        public bool IsConsolidation { get; set; }

        protected ReadingIntervals_Inverter Container { get { return (ReadingIntervals_Inverter)container; }  }

        public ReadingInterval_Inverter(ReadingIntervals_Inverter container, int index,
            int pvPowerCount, int powerCount, int energyCount, bool isConsolidation = false) : base(container, index)
        {
            IsConsolidation = isConsolidation;
            PVStringReadings = new IPVPowerReading[pvPowerCount];
            for (int i = 0; i < pvPowerCount; i++)
                if (isConsolidation)
                    PVStringReadings[i] = new PVPowerConsolidatedReading();
                else
                    PVStringReadings[i] = new PVPowerReading();

            PowerReadings = new IPowerReading[powerCount];
            for (int i = 0; i < powerCount; i++)
                if (isConsolidation)
                    PowerReadings[i] = new PowerConsolidatedReading();
                else
                    PowerReadings[i] = new PowerReading();

            EnergyReadings = new IPowerReading[energyCount];
            for (int i = 0; i < energyCount; i++)
                if (isConsolidation)
                    EnergyReadings[i] = new PowerConsolidatedReading();
                else
                    EnergyReadings[i] = new PowerReading();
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

        public float GridPower
        {
            get
            {
                if (Container.GridPowerIndex == -1) return 0.0f;
                return PowerReadings[Container.GridPowerIndex].Reading;
            }
            set
            {
                if (Container.GridPowerIndex >= 0)
                    PowerReadings[Container.GridPowerIndex].Reading = value;
            }
        }

        public float BatteryPower
        {
            get
            {
                if (Container.BatteryPowerIndex == -1) return 0.0f;
                return PowerReadings[Container.BatteryPowerIndex].Reading;
            }
            set
            {
                if (Container.BatteryPowerIndex >= 0)
                    PowerReadings[Container.BatteryPowerIndex].Reading = value;
            }
        }

        public float LoadUPSPower
        {
            get
            {
                if (Container.UpsPowerIndex == -1) return 0.0f;
                return PowerReadings[Container.UpsPowerIndex].Reading;
            }
            set
            {
                if (Container.UpsPowerIndex >= 0)
                    PowerReadings[Container.UpsPowerIndex].Reading = value;
            }
        }

        public float NonUPSPower
        {
            get
            {
                if (Container.LoadPowerIndex == -1) return 0.0f;
                return PowerReadings[Container.LoadPowerIndex].Reading;
            }
            set
            {
                if (Container.LoadPowerIndex >= 0)
                    PowerReadings[Container.LoadPowerIndex].Reading = value;
            }
        }

        public float DayCharge
        {
            get
            {
                if (Container.DayChgIndex == -1) return 0.0f;
                return EnergyReadings[Container.DayChgIndex].Reading;
            }
            set
            {
                if (Container.DayChgIndex >= 0)
                    EnergyReadings[Container.DayChgIndex].Reading = value;
            }
        }

        public float DayDisCharge
        {
            get
            {
                if (Container.DayDisChgIndex == -1) return 0.0f;
                return EnergyReadings[Container.DayDisChgIndex].Reading;
            }
            set
            {
                if (Container.DayDisChgIndex >= 0)
                    EnergyReadings[Container.DayDisChgIndex].Reading = value;
            }
        }

        public float DayImport
        {
            get
            {
                if (Container.DayImportIndex == -1) return 0.0f;
                return EnergyReadings[Container.DayImportIndex].Reading;
            }
            set
            {
                if (Container.DayImportIndex >= 0)
                    EnergyReadings[Container.DayImportIndex].Reading = value;
            }
        }

        public float DayExport
        {
            get
            {
                if (Container.DayExportIndex == -1) return 0.0f;
                return EnergyReadings[Container.DayExportIndex].Reading;
            }
            set
            {
                if (Container.DayExportIndex >= 0)
                    EnergyReadings[Container.DayExportIndex].Reading = value;
            }
        }

        public float DayProd
        {
            get
            {
                if (Container.DayProdIndex == -1) return 0.0f;
                return EnergyReadings[Container.DayProdIndex].Reading;
            }
            set
            {
                if (Container.DayProdIndex >= 0)
                    EnergyReadings[Container.DayProdIndex].Reading = value;
            }
        }

        public float DayLoad
        {
            get
            {
                if (Container.DayLoadIndex == -1) return 0.0f;
                return EnergyReadings[Container.DayLoadIndex].Reading;
            }
            set
            {
                if (Container.DayLoadIndex >= 0)
                    EnergyReadings[Container.DayLoadIndex].Reading = value;
            }
        }

        [JsonIgnore]
        public bool SolarLimitedByPrice {  get { return (SellPrice ?? 0.0) >= 0.0; } }

        public float? BuyPrice { get; set; }
        public float? SellPrice { get; set; }

        public void SetDayLoad(ReadingIntervals_Inverter container, float value)
        {
            if (container.DayLoadIndex >= 0)
                EnergyReadings[container.DayLoadIndex].Reading = value;
        }

        public override ReadingInterval_Inverter CreateCopy()
        {
            var copy = base.CreateCopy();

            copy.PVStringReadings = new IPVPowerReading[PVStringReadings.Length];
            for (int i = 0; i < PVStringReadings.Length; i++)
                if (IsConsolidation)
                    copy.PVStringReadings[i] = ((PVPowerConsolidatedReading)PVStringReadings[i]).CreateCopy();
                else
                    copy.PVStringReadings[i] = ((PVPowerReading)PVStringReadings[i]).CreateCopy();

            copy.PowerReadings = new IPowerReading[PowerReadings.Length];
            for (int i = 0; i < PowerReadings.Length; i++)
                if (IsConsolidation)
                    copy.PowerReadings[i] = ((PowerConsolidatedReading)PowerReadings[i]).CreateCopy();
                else
                    copy.PowerReadings[i] = ((PowerReading)PowerReadings[i]).CreateCopy();

            copy.EnergyReadings = new IPowerReading[EnergyReadings.Length];
            for (int i = 0; i < EnergyReadings.Length; i++)
                if (IsConsolidation)
                    copy.EnergyReadings[i] = ((PowerConsolidatedReading)EnergyReadings[i]).CreateCopy();
                else
                    copy.EnergyReadings[i] = ((PowerReading)EnergyReadings[i]).CreateCopy();

            return copy;
        }
    }

    public record class ReadingInterval_ConsolidatedInverter : ReadingInterval_Inverter
    {
        public ReadingInterval_ConsolidatedInverter(ReadingIntervals_Inverter container, int index, int pvPowerCount, int powerCount, int energyCount) : base(container, index, pvPowerCount, powerCount, energyCount, true)
        {

        }
    }

    
}

