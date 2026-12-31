using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace TaranisInterfaces
{
    public enum BuySellType
    {
        NoActivity,
        Sell,
        Buy,
        SellSurplus
    }

    public static class BuySellTypeExtensions
    {
        public static string ToName(this BuySellType type)
        {
            return type switch
            {
                BuySellType.NoActivity => "No Activity",
                BuySellType.Buy => "Buying from Grid",
                BuySellType.Sell => "Selling from Battery",
                BuySellType.SellSurplus => "Selling surplus solar only",
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        } 
    }

    public enum AdvancedPriceType
    {
        Low,
        Predicted,
        High
    }

    public enum IntervalType
    {
        TenSecond,
        Minute,
        FiveMinute,
        ThirtyMinute,
        Hour,
        Day
    }

    public static class IntervalTypeExtensions
    {
        public static int ToSeconds(this IntervalType type)
        {
            return type switch
            {
                IntervalType.TenSecond => 10,
                IntervalType.Minute => 60,
                IntervalType.FiveMinute => 300,
                IntervalType.ThirtyMinute => 30 * 60,
                IntervalType.Hour => 60 * 60,
                IntervalType.Day => 24 * 60 * 60,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }
    }

    public enum PowerMeasureType
    {
        GridPower = 0,
        BatteryPower = 1,
        UPSPower = 2,
        InternalPower = 3,
        LoadPower = 4,      // Generally not used when all load power is supplied via UPS Port
        GeneratorPower = 5  // Not used by most users
    }

    public enum EnergyMeasureType
    {
        DayChg = 0,
        DayDisChg = 1,
        DayImport = 2,
        DayExport = 3,
        DayProd = 4,
        DayLoad = 5
    }

    public enum ModbusRegisterType
    {
        U_Word,
        S_Word,
        U_DoubleWord,
        S_DoubleDoubleWord,
        Bits_16
    }

    public static class ModbusRegisterTypeExtensions
    {
        public static string ToName(this ModbusRegisterType type)
        {
            return type switch
            {
                ModbusRegisterType.U_Word => "Unsigned Word",
                ModbusRegisterType.S_Word => "Signed Word",
                ModbusRegisterType.U_DoubleWord => "Unsigned Double Word",
                ModbusRegisterType.S_DoubleDoubleWord => "Signed Double Word",
                ModbusRegisterType.Bits_16 => "16 Boolean Bit Values",
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }

        public static ushort ToWordCount(this ModbusRegisterType type)
        {
            return type switch
            {
                ModbusRegisterType.U_Word => 1,
                ModbusRegisterType.S_Word => 1,
                ModbusRegisterType.U_DoubleWord => 2,
                ModbusRegisterType.S_DoubleDoubleWord => 2,
                ModbusRegisterType.Bits_16 => 1,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }

        public static bool IsSigned(this ModbusRegisterType type)
        {
            return type switch
            {
                ModbusRegisterType.U_Word => false,
                ModbusRegisterType.S_Word => true,
                ModbusRegisterType.U_DoubleWord => false,
                ModbusRegisterType.S_DoubleDoubleWord => true,
                ModbusRegisterType.Bits_16 => false,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EnergyUnit
    {
        V,
        A,
        W,
        kW,
        kWh,
        Hz,
        C,
        [JsonStringEnumMemberName("%")]
        Per,
        B,
        T,
        DeyeTOU_Bits,
        DeyeWorkMode
    }

    public static class EnergyUnitExtensions
    {
        public static string ToUnitString(this EnergyUnit unit)
        {
            return unit switch
            {
                EnergyUnit.V => "V",
                EnergyUnit.A => "A",
                EnergyUnit.W => "W",
                EnergyUnit.kW => "kW",
                EnergyUnit.kWh => "kWh",
                EnergyUnit.Hz => "Hz",
                EnergyUnit.C => "C",
                EnergyUnit.Per => "%",
                EnergyUnit.B => "B",
                EnergyUnit.T => "T",
                EnergyUnit.DeyeTOU_Bits => "TOU",
                EnergyUnit.DeyeWorkMode => "WMode",
                _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
            };
        }

        public static string ToFullName(this EnergyUnit unit)
        {
            return unit switch
            {
                EnergyUnit.V => "Volts",
                EnergyUnit.A => "Amps",
                EnergyUnit.W => "Watts",
                EnergyUnit.kW => "Kilowatts",
                EnergyUnit.kWh => "Kilowatt Hours",
                EnergyUnit.Hz => "Hertz",
                EnergyUnit.C => "Temperature (Celsius)",
                EnergyUnit.Per => "%",
                EnergyUnit.B => "Booleans",
                EnergyUnit.T => "Time",
                EnergyUnit.DeyeTOU_Bits => "Time of Use",
                EnergyUnit.DeyeWorkMode => "Work Mode",
                _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
            };
        }
    }

    public enum DeyeSystemWorkMode
    {
        SellingFirst,
        ZeroExportToLoad,
        ZeroExportToCT
    }

    public enum InverterAttributeType
    {
        DayChg,
        DayDisChg,
        TotBatChg,
        TotBatDisChg,
        DayImport,
        DayExport,
        TotImport,
        TotExport,
        GridHz,
        DayProd,
        GridPower,
        InverterUPSPower,
        DayLoad,
        TotalLoad,
        ACTotal,
        PV1Power,
        PV2Power,
        PV3Power,
        InvBatV,
        InvBatPower,
        InvSOC,
        BatCapShutdown,
        BatCapRestart,
        BatCapLow,
        GridChargeSOC,
        GridChargeEnable,
        SystemWorkMode,
        MaxSellPower,
        SolarSellEnable,
        TOUSellingControl,
        TOUTime1,
        TOUTime2,
        TOUTime3,
        TOUTime4,
        TOUTime5,
        TOUTime6,
        TOUPowerTime1,
        TOUPowerTime2,
        TOUPowerTime3,
        TOUPowerTime4,
        TOUPowerTime5,
        TOUPowerTime6,
        TOUBatSOCTime1,
        TOUBatSOCTime2,
        TOUBatSOCTime3,
        TOUBatSOCTime4,
        TOUBatSOCTime5,
        TOUBatSOCTime6,
        TOUCtlBitsTime1,
        TOUCtlBitsTime2,
        TOUCtlBitsTime3,
        TOUCtlBitsTime4,
        TOUCtlBitsTime5,
        TOUCtlBitsTime6,
        BatSOC,
        BatV,
        BatA,

    }
}
