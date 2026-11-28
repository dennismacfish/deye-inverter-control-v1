
using TaranisInterfaces;
using ModbusUtilities;

namespace Settings
{
    public class DeyeModbus
    {
        // Modbus Registers must be listed in ascending order of Address; Address gaps are allowed
        // The registers are retrieved in contiguous groups where possible
        // This reduces the number of modbus calls required

        
        private static ModbusRegisterAttributes[] deyeRegisters =
        [
            new ModbusRegisterAttributes(70, ModbusRegisterType.U_Word, InverterAttributeType.DayChg, 0.1),    //OK
            new ModbusRegisterAttributes(71, ModbusRegisterType.U_Word, InverterAttributeType.DayDisChg, 0.1),    //OK
            new ModbusRegisterAttributes(72, ModbusRegisterType.U_DoubleWord, InverterAttributeType.TotBatChg, 0.1),  //OK
            new ModbusRegisterAttributes(74, ModbusRegisterType.U_DoubleWord, InverterAttributeType.TotBatDisChg, 0.1),    //OK
            new ModbusRegisterAttributes(76, ModbusRegisterType.U_Word, InverterAttributeType.DayImport, 0.1),    //OK
            new ModbusRegisterAttributes(77, ModbusRegisterType.U_Word, InverterAttributeType.DayExport, 0.1),        //OK
            new ModbusRegisterAttributes(78, ModbusRegisterType.U_DoubleWord, InverterAttributeType.TotImport, 0.1, secondWordAddress: 80), //OK
            new ModbusRegisterAttributes(79, ModbusRegisterType.U_Word, InverterAttributeType.GridHz, 0.01),          //OK
            new ModbusRegisterAttributes(81, ModbusRegisterType.U_DoubleWord, InverterAttributeType.TotExport, 0.1),    //OK
            new ModbusRegisterAttributes(84, ModbusRegisterType.U_Word, InverterAttributeType.DayLoad, 0.1),        //OK
            new ModbusRegisterAttributes(85, ModbusRegisterType.U_DoubleWord, InverterAttributeType.TotalLoad, 0.1),        //OK
            new ModbusRegisterAttributes(108, ModbusRegisterType.U_Word, InverterAttributeType.DayProd, 0.1),        //OK
            // new ModbusRegister(167, ModbusRegisterType.S_Word, "Internal CT L1 Power", "IntCTL1W", 1.0, EnergyUnit.W),
            // new ModbusRegister(168, ModbusRegisterType.S_Word, "Internal CT L2 Power", "IntCTL2W", 1.0, EnergyUnit.W),
            new ModbusRegisterAttributes(169, ModbusRegisterType.S_Word, InverterAttributeType.GridPower, 0.01),             //OK
            // new ModbusRegister(170, ModbusRegisterType.S_Word, "External CT L1 Power", "ExtCTL1W", 1.0, EnergyUnit.W),
            // new ModbusRegister(171, ModbusRegisterType.S_Word, "External CT L2 Power", "ExtCTL2W", 1.0, EnergyUnit.W),
            new ModbusRegisterAttributes(173, ModbusRegisterType.S_Word, InverterAttributeType.InverterUPSPower, 0.001),          //OK
            //new ModbusRegister(174, ModbusRegisterType.S_Word, InverterAttributeType.LoadPower, 0.001),        //OK
            new ModbusRegisterAttributes(175, ModbusRegisterType.S_Word, InverterAttributeType.ACTotal, 0.001),      //OK
            // new ModbusRegister(178, ModbusRegisterType.S_Word, "Load Power", "LoadW", 1.0, EnergyUnit.W),
            // new ModbusRegister(182, ModbusRegisterType.S_Word, "Battery Temperature", "BatC", 0.1, EnergyUnit.C, -100),  //OK
            new ModbusRegisterAttributes(183, ModbusRegisterType.U_Word, InverterAttributeType.InvBatV, 0.01),     //OK
            new ModbusRegisterAttributes(184, ModbusRegisterType.U_Word, InverterAttributeType.InvSOC),             //OK                                                                                             
            // new ModbusRegister(184, ModbusRegisterType.U_Word, InverterAttributeType.SOC, 1.0),             //OK
            new ModbusRegisterAttributes(186, ModbusRegisterType.U_Word, InverterAttributeType.PV1Power),                  //OK
            new ModbusRegisterAttributes(187, ModbusRegisterType.U_Word, InverterAttributeType.PV2Power),                  //OK
            new ModbusRegisterAttributes(188, ModbusRegisterType.U_Word, InverterAttributeType.PV3Power),                  //OK
            new ModbusRegisterAttributes(190, ModbusRegisterType.S_Word, InverterAttributeType.InvBatPower),

            new ModbusRegisterAttributes(217, ModbusRegisterType.U_Word, InverterAttributeType.BatCapShutdown),
            new ModbusRegisterAttributes(218, ModbusRegisterType.U_Word, InverterAttributeType.BatCapRestart),
            new ModbusRegisterAttributes(219, ModbusRegisterType.U_Word, InverterAttributeType.BatCapLow),

            new ModbusRegisterAttributes(229, ModbusRegisterType.U_Word, InverterAttributeType.GridChargeSOC),
            //new ModbusRegister(232, ModbusRegisterType.U_Word, InverterAttributeType.GridChargeEnable, 1.0),

            new ModbusRegisterAttributes(244, ModbusRegisterType.U_Word, InverterAttributeType.SystemWorkMode),
            new ModbusRegisterAttributes(245, ModbusRegisterType.U_Word, InverterAttributeType.MaxSellPower),

            // I believe turning this off prevents any export from either battery or PV array
            new ModbusRegisterAttributes(247, ModbusRegisterType.U_Word, InverterAttributeType.SolarSellEnable),

            //
            // Time of Use - Selling control booleans
            // Bit 0: (0) Disable TOU Selling; (1) Enable TOU Selling
            // Bit 1: Monday (0) Disable; (1) Enable
            // Bit 2: Tuesday (0) Disable; (1) Enable
            // Bit 3: Wednesday (0) Disable; (1) Enable
            // Bit 4: Thursday (0) Disable; (1) Enable
            // Bit 5: Friday (0) Disable; (1) Enable
            // Bit 6: Saturday (0) Disable; (1) Enable
            // Bit 7: Sunday (0) Disable; (1) Enable
            // Bit 8: Spanish Mode 3 (0) Off; (1) On    - Should probably leave this off
            //
            // TOU selling enabled for every day of the week: 255
            // TOU selling disabled for every day of the week: 254 or any value with 0 in the first bit
            //
            new ModbusRegisterAttributes(248, ModbusRegisterType.Bits_16, InverterAttributeType.TOUSellingControl),

            //
            // The following 6 registers contain the start time for each of the 6 time periods.
            // Range is 0000 for 12:00AM to 2359 for 11:59PM.
            // The end time is the start time of the next period. 
            // The start time for the first period (T1) is normally set to 0000. (not sure what happens if it is not 0000)
            // Note that the inverter forces the time periods to be contiguous - no gaps
            //

            new ModbusRegisterAttributes(250, ModbusRegisterType.U_Word, InverterAttributeType.TOUTime1),
            new ModbusRegisterAttributes(251, ModbusRegisterType.U_Word, InverterAttributeType.TOUTime2),
            new ModbusRegisterAttributes(252, ModbusRegisterType.U_Word, InverterAttributeType.TOUTime3),             
            new ModbusRegisterAttributes(253, ModbusRegisterType.U_Word, InverterAttributeType.TOUTime4),
            new ModbusRegisterAttributes(254, ModbusRegisterType.U_Word, InverterAttributeType.TOUTime5),
            new ModbusRegisterAttributes(255, ModbusRegisterType.U_Word, InverterAttributeType.TOUTime6),

            //
            // The following 6 registers contain the maximum power for each of the 6 time periods.
            //

            new ModbusRegisterAttributes(256, ModbusRegisterType.U_Word, InverterAttributeType.TOUPowerTime1),
            new ModbusRegisterAttributes(257, ModbusRegisterType.U_Word, InverterAttributeType.TOUPowerTime2),
            new ModbusRegisterAttributes(258, ModbusRegisterType.U_Word, InverterAttributeType.TOUPowerTime3),
            new ModbusRegisterAttributes(259, ModbusRegisterType.U_Word, InverterAttributeType.TOUPowerTime4),
            new ModbusRegisterAttributes(260, ModbusRegisterType.U_Word, InverterAttributeType.TOUPowerTime5),
            new ModbusRegisterAttributes(261, ModbusRegisterType.U_Word, InverterAttributeType.TOUPowerTime6),

            //
            // The following 6 registers contain the battery SOC% for each of the 6 time periods. 
            // If Charging is enabled, it will charge from Grid or Generator up to this value; 
            // If Selling is enabled, it will sell when SOC is above this value
            // Values are  0 - 100
            //

            new ModbusRegisterAttributes(268, ModbusRegisterType.U_Word, InverterAttributeType.TOUBatSOCTime1),
            new ModbusRegisterAttributes(269, ModbusRegisterType.U_Word, InverterAttributeType.TOUBatSOCTime2),
            new ModbusRegisterAttributes(270, ModbusRegisterType.U_Word, InverterAttributeType.TOUBatSOCTime3),
            new ModbusRegisterAttributes(271, ModbusRegisterType.U_Word, InverterAttributeType.TOUBatSOCTime4),
            new ModbusRegisterAttributes(272, ModbusRegisterType.U_Word, InverterAttributeType.TOUBatSOCTime5),
            new ModbusRegisterAttributes(273, ModbusRegisterType.U_Word, InverterAttributeType.TOUBatSOCTime6),

            //
            // The following 6 registers contain the following boolean bits ( 0 = off; 1 = on)
            // Bit 0: Grid Charge 
            // Bit 1: Generator Charge
            // Bit 2: God / Administrator mode - Appears to be always On (1) 
            // Bit 3: Business Unit Model - Appears to be always Off (0) - Wierd
            // Bit 4: Continuous High / Central Heahing ? - Appears to be always Off (0) - Wierd
            // Bit 6: Grid Sell - This was not documented but found by toggling the "Sell to Grid" setting in the inverter. 
            // Other Bits: No documentation found and appear to be always off (0) 
            //

            new ModbusRegisterAttributes(274, ModbusRegisterType.Bits_16, InverterAttributeType.TOUCtlBitsTime1),
            new ModbusRegisterAttributes(275, ModbusRegisterType.Bits_16, InverterAttributeType.TOUCtlBitsTime2),
            new ModbusRegisterAttributes(276, ModbusRegisterType.Bits_16, InverterAttributeType.TOUCtlBitsTime3),
            new ModbusRegisterAttributes(277, ModbusRegisterType.Bits_16, InverterAttributeType.TOUCtlBitsTime4),
            new ModbusRegisterAttributes(278, ModbusRegisterType.Bits_16, InverterAttributeType.TOUCtlBitsTime5),
            new ModbusRegisterAttributes(279, ModbusRegisterType.Bits_16, InverterAttributeType.TOUCtlBitsTime6),

            

            //
            // 0 - Battery Priority
            // 1 - Load Priority 
            //
            // Not sure how this is differentiated from sale from battery or sale from both solar and battery
            //

            // new ModbusRegister(243, ModbusRegisterType.U_Word, "Energy Mgmt Mode", "EMM_B", 1.0, EnergyUnit.B),  

            //
            // 0 - Solar photovoltaic does not sell electricity
            // 1 - Solar power sales 
            //
            // Not sure how this is differentiated from sale from battery or sale from both solar and battery
            //

            // new ModbusRegister(247, ModbusRegisterType.U_Word, "Solar Selling", "PV_Sell_B", 1.0, EnergyUnit.B),     

            

            

            

            //
            // The following 6 registers contain the battery voltage for each of the 6 time periods.
            // These are probably used in conjunction with the SOC% registers below to determine when to charge or sell to the grid.
            // Best to leave these alone. They may be more relevant with lead acid batteries.
            //

            // new ModbusRegister(262, ModbusRegisterType.U_Word, "Time 1 - BatV", "T1_BatV", 0.01, EnergyUnit.V /* , canWrite: true */),
            // new ModbusRegister(263, ModbusRegisterType.U_Word, "Time 2 - BatV", "T2_BatV", 0.01, EnergyUnit.V /* , canWrite: true */),
            // new ModbusRegister(264, ModbusRegisterType.U_Word, "Time 3 - BatV", "T3_BatV", 0.01, EnergyUnit.V /* , canWrite: true */),
            // new ModbusRegister(265, ModbusRegisterType.U_Word, "Time 4 - BatV", "T4_BatV", 0.01, EnergyUnit.V /* , canWrite: true */),
            // new ModbusRegister(266, ModbusRegisterType.U_Word, "Time 5 - BatV", "T5_BatV", 0.01, EnergyUnit.V /* , canWrite: true */),
            // new ModbusRegister(267, ModbusRegisterType.U_Word, "Time 6 - BatV", "T6_BatV", 0.01, EnergyUnit.V /* , canWrite: true */),

            

            // new ModbusRegister(268, ModbusRegisterType.U_Word, "Time 1 - SOC%", "T1_SOC%", 1.0, EnergyUnit.Per, canWrite: true),
            // new ModbusRegister(269, ModbusRegisterType.U_Word, "Time 2 - SOC%", "T2_SOC%", 1.0, EnergyUnit.Per, canWrite: true),
            // new ModbusRegister(270, ModbusRegisterType.U_Word, "Time 3 - SOC%", "T3_SOC%", 1.0, EnergyUnit.Per, canWrite: true),
            // new ModbusRegister(271, ModbusRegisterType.U_Word, "Time 4 - SOC%", "T4_SOC%", 1.0, EnergyUnit.Per, canWrite: true),
            // new ModbusRegister(272, ModbusRegisterType.U_Word, "Time 5 - SOC%", "T5_SOC%", 1.0, EnergyUnit.Per, canWrite: true),
            // new ModbusRegister(273, ModbusRegisterType.U_Word, "Time 6 - SOC%", "T6_SOC%", 1.0, EnergyUnit.Per, canWrite: true),

            

            // new ModbusRegister(274, ModbusRegisterType.U_Word, "Time 1 - Charge/Sell", "T1_B", 1.0, EnergyUnit.B, canWrite: true),
            // new ModbusRegister(275, ModbusRegisterType.U_Word, "Time 2 - Charge/Sell", "T2_B", 1.0, EnergyUnit.B, canWrite: true),
            // new ModbusRegister(276, ModbusRegisterType.U_Word, "Time 3 - Charge/Sell", "T3_B", 1.0, EnergyUnit.B, canWrite: true),
            // new ModbusRegister(277, ModbusRegisterType.U_Word, "Time 4 - Charge/Sell", "T4_B", 1.0, EnergyUnit.B, canWrite: true),
            // new ModbusRegister(278, ModbusRegisterType.U_Word, "Time 5 - Charge/Sell", "T5_B", 1.0, EnergyUnit.B, canWrite: true),
            // new ModbusRegister(279, ModbusRegisterType.U_Word, "Time 6 - Charge/Sell", "T6_B", 1.0, EnergyUnit.B, canWrite: true),

            new ModbusRegisterAttributes(316, ModbusRegisterType.U_Word, InverterAttributeType.BatSOC),             //OK
            new ModbusRegisterAttributes(317, ModbusRegisterType.U_Word, InverterAttributeType.BatV, 0.01),     //OK
            new ModbusRegisterAttributes(318, ModbusRegisterType.S_Word, InverterAttributeType.BatA),            //OK
            // new ModbusRegister(319, ModbusRegisterType.S_Word, "Battery Temperature", "BatC", 0.1, EnergyUnit.C, -100)   //OK
        ];

        public static ModbusRegisterAttributes[] DeyeRegisters { get { return deyeRegisters; } }

        public static ModbusRegisterAttributes GetModbusRegisterFromAttributeType(InverterAttributeType type)
        {
            foreach (ModbusRegisterAttributes register in DeyeRegisters)
                if (register.AttributeType == type)
                    return register;
            throw new Exception("InverterAttributeType " + type.ToString() + " not found in DeyeRegisters");
        }


        // The following are helper functions for Deye Time Of Use (TOU) Selling Control Register (Register 248)
        public static bool TOUActive(ushort touSellingControlRegisterValue)
        {
            // Check if the first bit (bit 0) is set to 1, indicating that TOU selling is enabled
            return (touSellingControlRegisterValue & 0x01) == 1;
        }

        public static bool IsTOUSellingEnabledForDay(ushort touSellingControlRegisterValue, DayOfWeek day)
        {
            // Check if TOU selling is active
            if (!TOUActive(touSellingControlRegisterValue))
            {
                return false; // TOU selling is not active
            }
            // Determine the bit position for the given day of the week
            int bitPosition = (int)day + 1; // Monday is bit 1, Sunday is bit 7
            // Check if the corresponding bit for the day is set to 1
            return (touSellingControlRegisterValue & (1 << bitPosition)) != 0;
        }

        public static ushort SetTOUActive(ushort touSellingControlRegisterValue, bool enable)
        {
            if (enable)
            {
                // Set the first bit (bit 0) to 1 to enable TOU selling
                return (ushort)(touSellingControlRegisterValue | 0x01);
            }
            else
            {
                // Clear the first bit (bit 0) to 0 to disable TOU selling
                return (ushort)(touSellingControlRegisterValue & ~0x01);
            }
        }

        public static ushort SetTOUSellingForDay(ushort touSellingControlRegisterValue, DayOfWeek day, bool enable)
        {
            // Determine the bit position for the given day of the week
            int bitPosition = (int)day + 1; // Monday is bit 1, Sunday is bit 7
            if (enable)
            {
                // Set the corresponding bit for the day to 1 to enable TOU selling for that day
                return (ushort)(touSellingControlRegisterValue | (1 << bitPosition));
            }
            else
            {
                // Clear the corresponding bit for the day to 0 to disable TOU selling for that day
                return (ushort)(touSellingControlRegisterValue & ~(1 << bitPosition));
            }
        } 
    }
}
