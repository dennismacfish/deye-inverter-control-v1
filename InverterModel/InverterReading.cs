using System;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using EnergyUtilities;
using ModbusUtilities;
using TaranisInterfaces;

namespace InverterModel
{
    public partial class InverterReading : ObservableObject
    {
        [ObservableProperty]
        public partial double? GridPower { get; set; }       
        [ObservableProperty]
        public partial double? LoadUPSPower { get; set; }
        public double? InverterUPSPower 
        { 
            get
            {
                if (LoadUPSPower is null || GridPower is null)
                {
                    return null;
                }
                return LoadUPSPower - GridPower;
            }
        }
        
        public double? LoadUPSPowerKw
        {
            get 
            {
                if (LoadUPSPower is null) { return null; }
                return LoadUPSPower / 1000.0; 
            }
        }
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(PVTotalPower), nameof(PVTotalPowerKw))]
        public partial ushort? PV1Power { get; set; }
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(PVTotalPower), nameof(PVTotalPowerKw))]
        public partial ushort? PV2Power { get; set; }
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(PVTotalPower), nameof(PVTotalPowerKw))]
        public partial ushort? PV3Power { get; set; }
        public ulong? PVTotalPower
        {
            get
            {
                if (PV1Power is null && PV2Power is null && PV3Power is null)
                {
                    return null;
                }
                else
                {
                    return (ulong)(PV1Power ?? 0) + (ulong)(PV2Power ?? 0) + (ulong)(PV3Power ?? 0);
                }
            }
        }
        public double? PVTotalPowerKw
        {
            get
            {
                if (PVTotalPower is null)
                {
                    return null;
                }
                else
                {
                    return (double)PVTotalPower / 1000.0;
                }
            }
        }

        [ObservableProperty]
        public partial double DayProduction { get; set; }
        [ObservableProperty]
        public partial double DayImport { get; set; }
        [ObservableProperty]
        public partial double DayExport { get; set; }
        [ObservableProperty]
        public partial double DayCharge { get; set; }
        [ObservableProperty]
        public partial double DayDischarge { get; set; }
        [ObservableProperty]
        public partial double DayConsumption { get; set; }
        [ObservableProperty]
        public partial ushort InvBatV { get; set; }
        [ObservableProperty]
        public partial short BatA { get; set; }
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(InvBatPowerKw))]
        public partial short? InvBatPower { get; set; }
        public float? InvBatPowerKw 
        { 
            get
            {
                if (InvBatPower is null)
                    return null;
                return (float)(InvBatPower / 1000.0f);
            }
        }
        [ObservableProperty]
        public partial ushort InvSOC { get; set; }
        [ObservableProperty]
        public partial float CurrentSolarForecastFactor { get; set; }

        public InverterReading()
        {
            GridPower = null;
            LoadUPSPower = null;
            PV1Power = null;
            PV2Power = null;
            PV3Power = null;
            
            InvBatPower = null;
            CurrentSolarForecastFactor = 1.0f;
        }

        public InverterReading CloneReadings()
        {
            InverterReading copy = new InverterReading();
            copy.CopyFrom(this);
            return copy;
        }     

        public void CopyFrom(InverterReading other)
        {
            if (other == null) return;
            GridPower = other.GridPower;
            LoadUPSPower = other.LoadUPSPower;
            PV1Power = other.PV1Power;
            PV2Power = other.PV2Power;
            PV3Power = other.PV3Power;
            DayProduction = other.DayProduction;
            DayImport = other.DayImport;
            DayExport = other.DayExport;
            DayCharge = other.DayCharge;
            DayDischarge = other.DayDischarge;
            DayConsumption = other.DayConsumption;  
            InvBatV = other.InvBatV;
            InvBatPower = other.InvBatPower;
            InvSOC = other.InvSOC;
        }

        public void CopyFrom(InverterPowerReading powerReading)
        {
            if (powerReading == null) return;
            GridPower = powerReading.GridPower;
            LoadUPSPower = powerReading.LoadUPSPower;
            PV1Power = powerReading.PV1Power;
            PV2Power = powerReading.PV2Power;
            PV3Power = powerReading.PV3Power;
            InvBatPower = powerReading.InvBatPower;
            CurrentSolarForecastFactor = powerReading.CurrentSolarForecastFactor;
        }

        public void CopyFrom(InverterEnergyReading energyReading)
        {
            if (energyReading == null) return;
            DayProduction = energyReading.DayProduction;
            DayImport = energyReading.DayImport;
            DayExport = energyReading.DayExport;
            DayCharge = energyReading.DayCharge;
            DayDischarge = energyReading.DayDischarge;
            DayConsumption = energyReading.DayConsumption;
            InvBatV = energyReading.InvBatV;
            BatA = energyReading.BatA;
            InvSOC = energyReading.InvSOC;
        }

        public void CopyFrom(InverterBatteryReading batteryReading)
        {
            if (batteryReading == null) return;
            InvBatV = batteryReading.BatV;
            BatA = batteryReading.BatA;
        }   
    } 
}
