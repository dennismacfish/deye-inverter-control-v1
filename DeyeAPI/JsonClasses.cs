using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;
using System.Timers;
using EnergyUtilities;
using TaranisInterfaces;

namespace DeyeAPI
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DeviceType
    {
        Collector,
        Battery,
        Inverter
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InverterMeasurePointType
    {
        RatedPower,
        CumulativeEnergyPurchased,
        CumulativeGridFeedIn,
        CumulativeConsumption,
        SOC,
        TotalChargeEnergy,
        TotalDischargeEnergy,
        TotalGeneratorProduction,
        UPSLoadPower,
        MIPower,
        DCVoltagePV1,
        DCVoltagePV2,
        DCVoltagePV3,
        DCVoltagePV4,
        DCCurrentPV1,
        DCCurrentPV2,
        DCCurrentPV3,
        DCCurrentPV4,
        PVDailyPowerGenerationActive,
        PVCumulativePowerGenerationActive,
        DCPowerPV1,
        DCPowerPV2,
        DCPowerPV3,
        DCPowerPV4,
        TotalDCInputPower,
        ACVoltageRUA,
        ACCurrentRUA,
        ACOutputFrequencyR,
        TotalActiveProduction,
        InverterOutputPowerL1L2,
        GridFrequency,
        GridVoltageL1L2,
        GridCurrentL1L2,
        ExternalCTPowerL1L2,
        LoadVoltageL1L2,
        TotalConsumptionPower,
        BatteryVoltage,
        BatteryCurrent,
        BatteryPower,
        DailyChargingEnergy,
        DailyDischargingEnergy,
        DailyActiveProduction,
        TotalGridPower,
        DailyGridFeedIn,
        DailyEnergyPurchased,
        DailyConsumption,
        [JsonStringEnumMemberName("DC Temperature")]
        DC_Temperature,
        [JsonStringEnumMemberName("AC Temperature")]
        AC_Temperature,
        [JsonStringEnumMemberName("Temperature- Battery")]
        TemperatureBattery,
        BatteryRatedCapacity,
        GenDailyRunTime,
        GeneratorFrequency,
        GenVoltage,
        TotalGenPower,
        DailyProductionGenerator,
        TotalProductionGenerator,
        PowerFactor,
        InverterTotalReactivePower,
        GridTotalReactivePower
    }

    

    public class MeasurementPoint
    {
        public EnergyUnit unit { get; set; }
        public string value { get; set; }
        public InverterMeasurePointType key { get; set; }

        [JsonIgnore]
        public long ValueAsLong
        {
            get
            {
                if (long.TryParse(value, out long result))
                {
                    return result;
                }
                else
                {
                    throw new Exception("MeasurementPoint.ValueAsLong is invalid: " + value);
                }
            }
        }

        [JsonIgnore]
        public double ValueAsDouble
        {
            get
            {
                if (double.TryParse(value, out double result))
                {
                    return result;
                }
                else
                {
                    throw new Exception("MeasurementPoint.ValueAsDouble is invalid: " + value);
                }
            }
        }

        [JsonIgnore]
        public float ValueAsFloat
        {
            get
            {
                if (float.TryParse(value, out float result))
                {
                    return result;
                }
                else
                {
                    throw new Exception("MeasurementPoint.ValueAsFloat is invalid: " + value);
                }
            }
        }
    }

    public class Measurement
    {
        public string time { get; set; }
        public MeasurementPoint[] itemList { get; set; }

        [JsonIgnore]
        public DateTime Time 
        { 
            get 
            {
                if (long.TryParse(time, out long result))
                {
                    DateTimeOffset dateTimeOffset = DateTimeOffset.FromUnixTimeSeconds(result);
                    return dateTimeOffset.LocalDateTime;
                }
                else
                {
                    throw new Exception("MeasureMent.Time is invalid: " + time);
                }
            } 
        }
    }

    public class InverterMeasures
    {
        public string code { get; set; } = "";
        public string msg { get; set; } = "";
        public bool success { get; set; }
        public string requestId { get; set; } = "";
        public string deviceSn { get; set; } = "";
        public long deviceId { get; set; }
        public DeviceType deviceType { get; set; }
        public int granularity { get; set; } = 1;  // raw measurements are always at 1 minute intervals and do not contain granularity
        public Measurement[] dataList { get; set; }
    }

    public class JsonDevice
    {
        public string deviceSn { get; set; } = "";
        public long deviceId { get; set; } 
        public DeviceType deviceType { get; set; }
        public int connectStatus { get; set; }
        public long collectionTime { get; set; }
        public string productId { get; set; } = "";
        public long stationId { get; set; }

        public DateTime CollectionTime
        {
            get { return DateTimeOffset.FromUnixTimeMilliseconds(collectionTime * 1000).UtcDateTime; }
        }
    }

    public class JsonDeviceList
    {
        public string code { get; set; } = "";
        public string msg { get; set; } = "";
        public bool success { get; set; }
        public string requestId { get; set; } = "";
        public int total { get; set; } 
        public JsonDevice[] deviceListItems { get; set; }
    }
}
