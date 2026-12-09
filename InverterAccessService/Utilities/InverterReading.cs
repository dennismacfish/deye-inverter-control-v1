using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using TaranisInterfaces.InverterReadings;
using InverterAccessService.ModbusUtilities;



namespace InverterReading
{
    public record class InverterReading 
    {
        public DateTime ReadingTime { get; set; }
        private InverterPowerReading powerReading = new InverterPowerReading();
        private InverterEnergyReading energyReading = new InverterEnergyReading();
        private InverterBatteryConfig batteryCongig = new InverterBatteryConfig();

        public double? GridPower { get { return powerReading.GridPower; } internal set { powerReading.GridPower = value; } }
        public double? InverterUPSPower { get { return powerReading.InverterUPSPower; } internal set { powerReading.InverterUPSPower = value; } }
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

        public ushort? PV1Power { get { return powerReading.PV1Power; } internal set { powerReading.PV1Power = value; } }
        public ushort? PV2Power { get { return powerReading.PV2Power; } internal set { powerReading.PV2Power = value; } }
        public ushort? PV3Power { get { return powerReading.PV3Power; } internal set { powerReading.PV3Power = value; } }
        public ushort? PV4Power { get { return powerReading.PV4Power; } internal set { powerReading.PV4Power = value; } }
        public short? InvBatPower { get { return powerReading.InvBatPower; } internal set { powerReading.InvBatPower = value; } }
        public float CurrentSolarForecastFactor { get { return powerReading.CurrentSolarForecastFactor; } internal set { powerReading.CurrentSolarForecastFactor = value; } }
        public double DayProduction { get { return energyReading.DayProduction; } internal set { energyReading.DayProduction = value; } }
        public double DayCharge { get { return energyReading.DayCharge; } internal set { energyReading.DayCharge = value; } }
        public double DayDischarge { get { return energyReading.DayDischarge; } internal set { energyReading.DayDischarge = value; } }
        public double DayExport { get { return energyReading.DayExport; } internal set { energyReading.DayExport = value; } }
        public double DayImport { get { return energyReading.DayImport; } internal set { energyReading.DayImport = value; } }
        public double DayConsumption { get { return energyReading.DayConsumption; } internal set { energyReading.DayConsumption = value; } }
        public ushort InvBatV { get { return energyReading.InvBatV; } internal set { energyReading.InvBatV = value; } }
        public short BatA { get { return energyReading.BatA; } internal set { energyReading.BatA = value; } }
        public ushort InvSOC { get { return energyReading.InvSOC; } internal set { energyReading.InvSOC = value; } }
        public ushort? BatShutdownSOC { get { return batteryCongig.BatShutdownSOC; } internal set { batteryCongig.BatShutdownSOC = value; } }
        public ushort? BatRestartSOC { get { return batteryCongig.BatRestartSOC; } internal set { batteryCongig.BatRestartSOC = value; } }
        public ushort? BatLowSOC { get { return batteryCongig.BatLowSOC; } internal set { batteryCongig.BatLowSOC = value; } }
        public ushort? GridChargeSOC { get { return batteryCongig.GridChargeSOC; } internal set { batteryCongig.GridChargeSOC = value; } }
        public bool? GridChargeEnable { get { return batteryCongig.GridChargeEnable; } internal set { batteryCongig.GridChargeEnable = value; } }
        
        public void LoadModbusValues(RegisterRangeForGroupId registerRange)
        {
            foreach (RegisterAttributesAndValues? register in registerRange.RegisterList)
            {
                if (register == null || register.IsSecondWordPlaceHolder)
                    continue;
                ModbusRegisterAttributes inverterRegister = register.ModbusRegister;

                double? value = RegisterAttributesAndValues.GetRegisterValue(register, registerRange);
                if (value is null) continue;

                switch (inverterRegister.AttributeType)
                {
                    case InverterAttributeType.GridPower:
                        GridPower = value;
                        break;
                    case InverterAttributeType.InverterUPSPower:
                        InverterUPSPower = value;
                        break;
                    case InverterAttributeType.PV1Power:
                        PV1Power = (ushort?)value;
                        break;
                    case InverterAttributeType.PV2Power:
                        PV2Power = (ushort?)value;
                        break;
                    case InverterAttributeType.PV3Power:
                        PV3Power = (ushort?)value;
                        break;
                    case InverterAttributeType.DayProd:
                        DayProduction = (double)value;
                        break;
                    case InverterAttributeType.DayChg:
                        DayCharge = (double)value;
                        break;
                    case InverterAttributeType.DayDisChg:
                        DayDischarge = (double)value;
                        break;
                    case InverterAttributeType.DayExport:
                        DayExport = (double)value;
                        break;
                    case InverterAttributeType.DayImport:
                        DayImport = (double)value;
                        break;
                    case InverterAttributeType.DayLoad:
                        DayConsumption = (double)value;
                        break;
                    case InverterAttributeType.InvBatV:
                        InvBatV = (ushort)value;
                        break;
                    case InverterAttributeType.InvBatPower:
                        InvBatPower = (short)value;
                        break;
                    case InverterAttributeType.InvSOC:
                        InvSOC = (ushort)value;
                        break;
                    case InverterAttributeType.BatCapShutdown:
                        BatShutdownSOC = (ushort?)value;
                        break;
                    case InverterAttributeType.BatCapRestart:
                        BatRestartSOC = (ushort?)value;
                        break;
                    case InverterAttributeType.BatCapLow:
                        BatLowSOC = (ushort?)value;
                        break;
                    case InverterAttributeType.GridChargeSOC:
                        GridChargeSOC = (ushort?)value;
                        break;
                    case InverterAttributeType.GridChargeEnable:
                        GridChargeEnable = (value is null ? null : ((ushort)value == 1 ? true : false));
                        break;
                }
            }
        }
        

        public InverterPowerReading GetPowerReading()
        {
            return powerReading;
        }

        public InverterEnergyReading GetEnergyReading()
        {
            return energyReading;
        }


    }
}
