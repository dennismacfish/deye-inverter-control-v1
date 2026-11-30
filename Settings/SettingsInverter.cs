using System;
using System.Collections.Generic;
using System.Text;

namespace Settings
{
    public record class SettingsInverter : SettingsBase
    {
        // The maximum capacity of the battery - represents 100% SOC
        // Units are kilowatt hours (kWh)
        public float Capacity { get; internal set; }

        // The maximum charge rate in watts
        public float MaxChargeRate { get; internal set; }

        // The maximumpower that can be taken from the grid in watts 
        public float MaxGridImport { get; internal set; }

        // The maximum power that can be exported to the grid in watts
        public float MaxGridExport { get; internal set; }

        // The maximum discharge rate in watts
        public float MaxDischargeRate { get; internal set; }

        // The lower battery capacity limit for grid export (Sell)
        // Units are kilowatt hours (kWh)
        public float MinSellCapacity { get; internal set; }

        // The battery capacity at which power is imported from the grid (Buy)
        // to prevent further battery discharge
        // Units are kilowatt hours (kWh)
        public float GridStartCapacity { get; internal set; }

        // The battery capacity at which power import from the grid stops
        // Units are kilowatt hours (kWh)
        public float GridStopCapacity { get; internal set; }

        public float MaxBatteryChargePower { get; internal set; }

        public float MaxBatteryDischargePower { get; internal set; }

        // Min allowed Feed-In price for battery export in cents
        public float MinSellPrice { get; internal set; }

        public float MaxSolarOutput { get; internal set; }

        public SettingsInverter() : base(nameof(SettingsInverter) + ".json")
        {
            Capacity = 30.0f;
            MaxChargeRate = 10000.0f;
            MaxGridImport = 12000.0f;
            MaxGridExport = 9000.0f;
            MaxDischargeRate = 10000.0f;
            MinSellCapacity = 12.0f;
            GridStartCapacity = 5.0f;
            GridStopCapacity = 8.0f;
            MinSellPrice = 1.0f;
            MaxSolarOutput = 13000;

            MaxBatteryChargePower = 9000f;
            MaxBatteryDischargePower = 11000f;
        }
    }

    
}
