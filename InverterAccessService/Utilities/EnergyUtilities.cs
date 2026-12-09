

using System.Text.Json.Serialization;
using TaranisInterfaces;


namespace InverterAccessService.Utilities
{
    public enum AttributeGroupId
    {
        Battery,
        Grid,
        Load,
        DayEnergy,
        TotalEnergy,
        Power,
        InverterConfig,
        TOUConfig

    }

    public class InverterAttribute
    {
        public InverterAttributeType Index { get; private set; }
        public string FullName { get; private set; }
        public string ShortName { get; private set; } 
        public EnergyUnit Unit { get; private set; }
        public ushort? BooleanMask { get; private set; }

        public InverterAttribute(InverterAttributeType index, string fullName, string shortName, EnergyUnit unit, ushort? booleanMask = null)
        {
            Index = index;
            FullName = fullName;   
            ShortName = shortName;
            Unit = unit;
            BooleanMask = booleanMask;
        }
    }

    public class AttributeGroup
    {
        public AttributeGroupId Id { get; private set; }
        public List<InverterAttributeType> AttributeTypes { get; private set; }
        public AttributeGroup(AttributeGroupId id, List<InverterAttributeType> attributes)
        {
            Id = id;
            AttributeTypes = attributes;
        }
    }



    public class InverterAttributes
    {
        private static readonly List<InverterAttribute> attributes;

        public static IReadOnlyList<InverterAttribute> Attributes => attributes.AsReadOnly();

        private static List<AttributeGroup> attributeGroups;

        public static IReadOnlyList<AttributeGroup> AttributeGroups => attributeGroups.AsReadOnly(); 
        
        public static InverterAttribute GetAttributeByAttributeType(InverterAttributeType type)
        {
            foreach (InverterAttribute attribute in attributes)
            {
                if (attribute.Index == type)
                    return attribute;
            }
            throw new Exception("InverterAttributeType " + type.ToString() + " not defined in InverterAttributes");
        }

        static InverterAttributes()
        {
            attributes = new List<InverterAttribute>();

            attributes.Add(new InverterAttribute(InverterAttributeType.DayChg, "Day Energy Charged", "DayChg", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.DayDisChg, "Day Energy Discharged", "DayDisChg", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.TotBatChg, "Total Battery Charge", "TotBatChg", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.TotBatDisChg, "Total Battery Discharge", "TotBatDisChg", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.DayImport, "Day Energy Imported", "DayImport", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.DayExport, "Day Energy Exported", "DayExport", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.TotImport, "Total Energy Imported", "TotImport", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.TotExport, "Total Energy Exported", "TotExport", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.GridHz, "Grid Frequency", "GridHz", EnergyUnit.Hz));
            attributes.Add(new InverterAttribute(InverterAttributeType.DayProd, "Day Production", "DayProd", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.GridPower, "Grid Power", "GridPower", EnergyUnit.kW));
            attributes.Add(new InverterAttribute(InverterAttributeType.InverterUPSPower, "UPS Power", "UPSPower", EnergyUnit.kW));
            //attributes.Add(new InverterAttribute(InverterAttributeType.LoadPower, "Load Power", "LoadPower", EnergyUnit.kW));
            attributes.Add(new InverterAttribute(InverterAttributeType.DayLoad, "Day Load", "DayLoad", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.TotalLoad, "Total Load", "TotalLoad", EnergyUnit.kWh));
            attributes.Add(new InverterAttribute(InverterAttributeType.ACTotal, "AC Total Power", "ACTotal", EnergyUnit.kW));
            attributes.Add(new InverterAttribute(InverterAttributeType.PV1Power, "PV1 Power", "PV1Power", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.PV2Power, "PV2 Power", "PV2Power", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.PV3Power, "PV3 Power", "PV3Power", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.InvBatV, "Battery Volts (Inv)", "InvBatV", EnergyUnit.V));
            attributes.Add(new InverterAttribute(InverterAttributeType.InvBatPower, "Battery Power (Inv)", "InvBatPower", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.InvSOC, "Battery SOC (Inv)", "InvSOC", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.BatCapShutdown, "Battery Shutdown SOC", "BatShut", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.BatCapRestart, "Battery Restart SOC", "BatShut", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.BatCapLow, "Battery Low SOC", "BatShut", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.GridChargeSOC, "Grid Charge SOC", "GridChg", EnergyUnit.Per));
            //attributes.Add(new InverterAttribute(InverterAttributeType.GridChargeEnable, "Grid Charge Enable", "GridChgEnable", EnergyUnit.B));
            attributes.Add(new InverterAttribute(InverterAttributeType.SystemWorkMode, "System Work Mode", "Sys Mode", EnergyUnit.DeyeWorkMode));
            attributes.Add(new InverterAttribute(InverterAttributeType.MaxSellPower, "Max Sell Power", "Max Sell", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.SolarSellEnable, "Enable Export", "Export", EnergyUnit.B));

            attributes.Add(new InverterAttribute(InverterAttributeType.TOUSellingControl, "TOU Selling Ctl", "TOUCtl", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUTime1, "TOU Time 1", "TOUTime1", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUTime2, "TOU Time 2", "TOUTime2", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUTime3, "TOU Time 3", "TOUTime3", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUTime4, "TOU Time 4", "TOUTime4", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUTime5, "TOU Time 5", "TOUTime5", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUTime6, "TOU Time 6", "TOUTime6", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUPowerTime1, "TOU Watts 1", "TOUWatts1", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUPowerTime2, "TOU Watts 2", "TOUWatts2", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUPowerTime3, "TOU Watts 3", "TOUWatts3", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUPowerTime4, "TOU Watts 4", "TOUWatts4", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUPowerTime5, "TOU Watts 5", "TOUWatts5", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUPowerTime6, "TOU Watts 6", "TOUWatts6", EnergyUnit.W));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUBatSOCTime1, "TOU SOC 1", "TOUSOC1", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUBatSOCTime2, "TOU SOC 2", "TOUSOC2", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUBatSOCTime3, "TOU SOC 3", "TOUSOC3", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUBatSOCTime4, "TOU SOC 4", "TOUSOC4", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUBatSOCTime5, "TOU SOC 5", "TOUSOC5", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUBatSOCTime6, "TOU SOC 6", "TOUSOC6", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUCtlBitsTime1, "TOU Chg 1", "TOUChg1", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUCtlBitsTime2, "TOU Chg 2", "TOUChg2", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUCtlBitsTime3, "TOU Chg 3", "TOUChg3", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUCtlBitsTime4, "TOU Chg 4", "TOUChg4", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUCtlBitsTime5, "TOU Chg 5", "TOUChg5", EnergyUnit.DeyeTOU_Bits));
            attributes.Add(new InverterAttribute(InverterAttributeType.TOUCtlBitsTime6, "TOU Chg 6", "TOUChg6", EnergyUnit.DeyeTOU_Bits));

            attributes.Add(new InverterAttribute(InverterAttributeType.BatSOC, "Battery SOC", "BatSOC", EnergyUnit.Per));
            attributes.Add(new InverterAttribute(InverterAttributeType.BatV, "Battery Voltage", "BatV", EnergyUnit.V));
            attributes.Add(new InverterAttribute(InverterAttributeType.BatA, "Battery Current", "BatA", EnergyUnit.A));

            attributeGroups = new List<AttributeGroup>
            {
                new AttributeGroup(AttributeGroupId.Battery, new List<InverterAttributeType>
                {
                    InverterAttributeType.InvBatV,
                    InverterAttributeType.InvSOC,
                    InverterAttributeType.BatA
                }),
                new AttributeGroup(AttributeGroupId.Grid, new List<InverterAttributeType>
                {
                    InverterAttributeType.GridHz 
                }),
                new AttributeGroup(AttributeGroupId.Load, new List<InverterAttributeType>
                {
                    InverterAttributeType.InverterUPSPower,
                    InverterAttributeType.GridPower,
                    InverterAttributeType.TotalLoad
                }),
                new AttributeGroup(AttributeGroupId.Power, new List<InverterAttributeType>
                {
                    InverterAttributeType.PV1Power,
                    InverterAttributeType.PV2Power,
                    InverterAttributeType.PV3Power,
                    InverterAttributeType.GridPower,
                    InverterAttributeType.InverterUPSPower,
                    InverterAttributeType.InvBatPower
                }),
                new AttributeGroup(AttributeGroupId.DayEnergy, new List<InverterAttributeType>
                {
                    InverterAttributeType.DayImport,
                    InverterAttributeType.DayExport,
                    InverterAttributeType.DayProd,
                    InverterAttributeType.DayChg,
                    InverterAttributeType.DayDisChg,
                    InverterAttributeType.DayLoad,
                    InverterAttributeType.InvBatV,
                    InverterAttributeType.BatA,
                    InverterAttributeType.InvSOC
                }),
                new AttributeGroup(AttributeGroupId.TotalEnergy, new List<InverterAttributeType>
                {
                    InverterAttributeType.TotImport,
                    InverterAttributeType.TotExport,
                    InverterAttributeType.TotalLoad
                }),
                new AttributeGroup(AttributeGroupId.InverterConfig, new List<InverterAttributeType>
                {
                    InverterAttributeType.BatCapShutdown,
                    InverterAttributeType.BatCapRestart,
                    InverterAttributeType.BatCapLow,
                    InverterAttributeType.GridChargeSOC,
                    InverterAttributeType.GridChargeEnable,
                    InverterAttributeType.SolarSellEnable,
                    InverterAttributeType.SystemWorkMode,
                    InverterAttributeType.MaxSellPower
                    
                }),
                new AttributeGroup(AttributeGroupId.TOUConfig, new List<InverterAttributeType>
                {
                    InverterAttributeType.SystemWorkMode,
                    InverterAttributeType.MaxSellPower,
                    InverterAttributeType.SolarSellEnable,
                    InverterAttributeType.TOUSellingControl,
                    InverterAttributeType.TOUTime1,
                    InverterAttributeType.TOUTime2,
                    InverterAttributeType.TOUTime3,
                    InverterAttributeType.TOUTime4,
                    InverterAttributeType.TOUTime5,
                    InverterAttributeType.TOUTime6,
                    InverterAttributeType.TOUPowerTime1,
                    InverterAttributeType.TOUPowerTime2,
                    InverterAttributeType.TOUPowerTime3,
                    InverterAttributeType.TOUPowerTime4,
                    InverterAttributeType.TOUPowerTime5,
                    InverterAttributeType.TOUPowerTime6,
                    InverterAttributeType.TOUBatSOCTime1,
                    InverterAttributeType.TOUBatSOCTime2,
                    InverterAttributeType.TOUBatSOCTime3,
                    InverterAttributeType.TOUBatSOCTime4,
                    InverterAttributeType.TOUBatSOCTime5,
                    InverterAttributeType.TOUBatSOCTime6,
                    InverterAttributeType.TOUCtlBitsTime1,
                    InverterAttributeType.TOUCtlBitsTime2,
                    InverterAttributeType.TOUCtlBitsTime3,
                    InverterAttributeType.TOUCtlBitsTime4,
                    InverterAttributeType.TOUCtlBitsTime5,
                    InverterAttributeType.TOUCtlBitsTime6
                })
            };  
        }
    }
        
}
