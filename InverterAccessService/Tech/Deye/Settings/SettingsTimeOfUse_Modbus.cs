using EnergyUtilities;
using InverterAccessService.ModbusUtilities;
using Settings;
using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using InverterAccessService.Utilities;

namespace Settings
{
    public record class SettingsTimeOfUse_Modbus : Settings.SettingsTimeOfUse
    {
        public SettingsTimeOfUse_Modbus() : base()
        {
        }

        public SettingsTimeOfUse_Modbus(SettingsTimeOfUse_Raw raw) : base(raw)
        {
        }

        public override SettingsTimeOfUse_Modbus CreateCopy()
        {
            var copy = this with { };

            for (int i = 0; i < TimePeriods.Length; i++)
            {
                copy.TimePeriods[i] = TimePeriods[i] with { };
                copy.TimePeriods[i].SetParent(copy);
            }
            return copy;
        }

        protected void ExtractModbusValues(RegisterRangeForGroupId registerRange)
        {
            foreach (RegisterAttributesAndValues register in registerRange.RegisterList)
            {
                if (register.IsSecondWordPlaceHolder)
                    continue;
                ModbusRegisterAttributes inverterRegister = register.ModbusRegister;

                double? value = RegisterAttributesAndValues.GetRegisterValue(register, registerRange);
                if (value is null) continue;

                switch (inverterRegister.AttributeType)
                {
                    case InverterAttributeType.SystemWorkMode:
                        systemWorkMode = (ushort)value;
                        break;
                    case InverterAttributeType.SolarSellEnable:
                        solarSellEnabled = (ushort)value;
                        break;
                    case InverterAttributeType.MaxSellPower:
                        maxSellPower = (ushort)value;
                        break;
                    case InverterAttributeType.TOUSellingControl:
                        touSellingControl = (ushort)value;
                        break;
                    case InverterAttributeType.TOUTime1:
                        TimePeriods[0].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime2:
                        TimePeriods[1].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime3:
                        TimePeriods[2].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime4:
                        TimePeriods[3].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime5:
                        TimePeriods[4].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime6:
                        TimePeriods[5].startTime = TimeSpanFromTouTime((ushort)value);
                        break;

                    case InverterAttributeType.TOUBatSOCTime1:
                        TimePeriods[0].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime2:
                        TimePeriods[1].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime3:
                        TimePeriods[2].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime4:
                        TimePeriods[3].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime5:
                        TimePeriods[4].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime6:
                        TimePeriods[5].batterySOC = (ushort)value;
                        break;

                    case InverterAttributeType.TOUCtlBitsTime1:
                        TimePeriods[0].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime2:
                        TimePeriods[1].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime3:
                        TimePeriods[2].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime4:
                        TimePeriods[3].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime5:
                        TimePeriods[4].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime6:
                        TimePeriods[5].controlBits = (ushort)value;
                        break;

                    case InverterAttributeType.TOUPowerTime1:
                        TimePeriods[0].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime2:
                        TimePeriods[1].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime3:
                        TimePeriods[2].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime4:
                        TimePeriods[3].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime5:
                        TimePeriods[4].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime6:
                        TimePeriods[5].power = (ushort)value;
                        break;

                }
            }
        }

        public RegisterRangeForGroupId[] StoreModbusValues()
        {
            var groupIds = GetAttributeGroups();
            RegisterRangeForGroupId[] registerRanges = new RegisterRangeForGroupId[groupIds.Length];
            for (int j = 0; j < groupIds.Length; j++)
            {
                var registerRange = new RegisterRangeForGroupId(DeyeModbus.DeyeRegisters, groupIds[j]);
                registerRanges[j] = registerRange;

                for (int i = 0; i < registerRange.RegisterList.Count; i++)
                {
                    RegisterAttributesAndValues register = registerRange.RegisterList[i];
                    if (register.IsSecondWordPlaceHolder)
                        continue;
                    ModbusRegisterAttributes inverterRegister = register.ModbusRegister;
                    ushort value = 0; ;
                    switch (inverterRegister.AttributeType)
                    {
                        case InverterAttributeType.SystemWorkMode:
                            value = systemWorkMode;
                            break;
                        case InverterAttributeType.SolarSellEnable:
                            value = solarSellEnabled;
                            break;
                        case InverterAttributeType.MaxSellPower:
                            value = maxSellPower;
                            break;

                        case InverterAttributeType.TOUSellingControl:
                            value = touSellingControl;
                            break;

                        case InverterAttributeType.TOUTime1:
                            value = TouTimeFromTimeSpan(TimePeriods[0].startTime);
                            break;
                        case InverterAttributeType.TOUTime2:
                            value = TouTimeFromTimeSpan(TimePeriods[1].startTime);
                            break;
                        case InverterAttributeType.TOUTime3:
                            value = TouTimeFromTimeSpan(TimePeriods[2].startTime);
                            break;
                        case InverterAttributeType.TOUTime4:
                            value = TouTimeFromTimeSpan(TimePeriods[3].startTime);
                            break;
                        case InverterAttributeType.TOUTime5:
                            value = TouTimeFromTimeSpan(TimePeriods[4].startTime);
                            break;
                        case InverterAttributeType.TOUTime6:
                            value = TouTimeFromTimeSpan(TimePeriods[5].startTime);
                            break;

                        case InverterAttributeType.TOUBatSOCTime1:
                            value = TimePeriods[0].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime2:
                            value = TimePeriods[1].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime3:
                            value = TimePeriods[2].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime4:
                            value = TimePeriods[3].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime5:
                            value = TimePeriods[4].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime6:
                            value = TimePeriods[5].batterySOC;
                            break;

                        case InverterAttributeType.TOUCtlBitsTime1:
                            value = TimePeriods[0].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime2:
                            value = TimePeriods[1].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime3:
                            value = TimePeriods[2].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime4:
                            value = TimePeriods[3].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime5:
                            value = TimePeriods[4].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime6:
                            value = TimePeriods[5].controlBits;
                            break;

                        case InverterAttributeType.TOUPowerTime1:
                            value = TimePeriods[0].power;
                            break;
                        case InverterAttributeType.TOUPowerTime2:
                            value = TimePeriods[1].power;
                            break;
                        case InverterAttributeType.TOUPowerTime3:
                            value = TimePeriods[2].power;
                            break;
                        case InverterAttributeType.TOUPowerTime4:
                            value = TimePeriods[3].power;
                            break;
                        case InverterAttributeType.TOUPowerTime5:
                            value = TimePeriods[4].power;
                            break;
                        case InverterAttributeType.TOUPowerTime6:
                            value = TimePeriods[5].power;
                            break;
                        default:
                            break;
                    }
                    register.CurrentValue = value;
                }
            }
            return registerRanges;
        }

        public static AttributeGroupId[] GetAttributeGroups()
        {
            AttributeGroupId[] attributeGroupIds = new AttributeGroupId[1];
            //attributeGroupIds[0] = AttributeGroupId.InverterConfig;
            attributeGroupIds[0] = AttributeGroupId.TOUConfig;

            return attributeGroupIds;
        }

        public static SettingsTimeOfUse_Modbus CreateFromModbus(RegisterRangeForGroupId[] registerRanges) 
        {
            SettingsTimeOfUse_Modbus settings = new SettingsTimeOfUse_Modbus();
            foreach (var registerRange in registerRanges)
            {
                if (registerRange is null)
                    Console.WriteLine("$$$$$$$$$$$$$$$$$$$$ RegisterRange is null!!!! In CreateFromModbus");
                else
                    settings.ExtractModbusValues(registerRange);
            }

            return settings;
        }
    }
}
