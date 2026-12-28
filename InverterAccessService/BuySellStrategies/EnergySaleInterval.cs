using Settings;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace InverterAccessService.BuySellStrategies
{
    // EnergySalesInterval wraps EnergyInterval
    // This allows values set in EnergyInterval to be altered in EnergySalesInterval
    // without affecting the original EnergyInterval
    public record class EnergySaleInterval 
    {
        private EnergyInterval BaseInterval { get; init; }

        public DateTime StartTime
        {
            get
            {
                return BaseInterval.StartTime;
            }
        }

        public BuySellStrategy_Core Container { get { return BaseInterval.Container; }}

        //********************* Pricing -----------------------

        // Forecast Buy Price
        public double BuyPrice { get { return BaseInterval.BuyPrice; } }

        // Forecast Sell Price - negative is a credit to our bill; positive is a charge against our bill
        public double SellPrice { get { return BaseInterval.SellPrice; } }


        //********************* Solar -----------------------

        public double InitialSolarAvailable_W { get { return BaseInterval.InitialSolarAvailable_W; } }

        public double SolarAvailableForSale_W 
        { 
            get { return BaseInterval.InitialSolarAvailable_W - (SolarToCharge_W + SolarToLoad_W ); } 
        }

        public double SolarAvailable_W
        {
            get 
            {
                if (BatteryStartCharge_kWh >= Container.SettingsInverter.AutoSellThreshold)
                    return 0.0;
                else
                    return SolarAvailableForSale_W; 
            }
        }

        // The amount of solar power (in watts) being exported to the grid
        // This value does not exist in EnergyInterval.
        // It only occurs when the battery is at full charge and there is surplus solar available
        public double SolarToGrid_W 
        { 
            get
            {
                if ( SellPrice <= 0.0 && BatteryStartCharge_kWh >= Container.SettingsInverter.AutoSellThreshold)
                    return SolarAvailableForSale_W;
                else
                    return 0.0;
            }
        } 

        // The amount of solar power (in watts) being used to charge the battery
        private double? _solarToCharge_W = null;
        public double SolarToCharge_W
        {
            get { return _solarToCharge_W ?? BaseInterval.SolarToCharge_W; }
            set
            {
                double requestedExtraSolarToCharge_W = value - SolarToCharge_W;
                if (requestedExtraSolarToCharge_W <= 0.0)
                {
                    _solarToCharge_W = value;
                    return;
                }
                double requestedExtraCharge = this.Container.IntervalEnergyFromPower(requestedExtraSolarToCharge_W);
                double chargeAvailable = this.Container.SettingsInverter.Capacity - BatteryEndCharge_kWh;
                if (chargeAvailable >= requestedExtraCharge)
                    _solarToCharge_W = value;
                else if (chargeAvailable <= 0.0)
                    return;
                else
                    _solarToCharge_W = SolarToCharge_W + this.Container.IntervalPowerFromEnergy(chargeAvailable);
            }
        }

        // The amount of solar power (in watts) being used to supply the load
        private double? _solarToLoad = null;
        public double SolarToLoad_W
        {
            get
            { return _solarToLoad ?? BaseInterval.SolarToLoad_W; }
            private set
            {
                _solarToLoad = value;
            }
        }

        //********************* Load -----------------------

        // The estimated load (in watts) 
        public double Load_W { get { return BaseInterval.Load_W; } }
        // The estimated energyloss (in watts) 
        public double PowerLoss_W { get { return BaseInterval.PowerLoss_W; } }
        public double TotalLoad_W { get { return BaseInterval.TotalLoad_W; } }


        //********************* Grid -----------------------

        // The power flowing too / from the grid
        // +ve - power is being imported from the grid (buy)
        // -ve - power is being exported to the grid (sell)
        // Units are watts

        // The amount of power (in watts) being supplied to the load from the grid
        private double? _gridToLoad = null;
        public double GridToLoad_W
        {
            get
            { return _gridToLoad ?? BaseInterval.GridToLoad_W; }
            private set
            {
                _gridToLoad = value;
            }
        }

        // The amount of power (in watts) being used to charge the battery from the grid
        private double _gridToCharge = 0.0;
        public double GridToCharge_W
        {
            get
            { return _gridToCharge; }
            set
            {
                _gridToCharge = value;
            }
        }

        public double TotalSellPower {  get { return BatteryToGrid_W + SolarToGrid_W; } }

        public double TotalGridPower
        {
            get
            {
                return GridToLoad_W + GridToCharge_W - BatteryToGrid_W - SolarToGrid_W;
            }
        }


        //********************* Battery -----------------------

        public double NetBatteryPower_W { get { return SolarToCharge_W + GridToCharge_W - (BatteryToLoad_W + BatteryToGrid_W); } }

        // This is the calculated minimum battery capacity allowed at this interval
        // It represents the minimum charge at this interval that allows the battery to remain at or above the set minimum for future intervals
        public double MinBatteryCharge_kWh 
        { 
            get { return BaseInterval.MinBatteryCharge_kWh; }
        }

        private double? _batteryStartCharge_kWh = null;
        // The battery capacity at the start of the interval (in kWh)
        public double BatteryStartCharge_kWh
        {
            get { return _batteryStartCharge_kWh ?? BaseInterval.BatteryStartCharge_kWh; }
            set
            {
                if (value < 0.0)
                    _batteryStartCharge_kWh = 0.0;
                else
                    _batteryStartCharge_kWh = Math.Round(value, 3);
            }
        }

        // The battery capacity at the end of the interval (in kWh)
        public double BatteryEndCharge_kWh
        {
            get 
            { 
                return BatteryStartCharge_kWh + Container.IntervalEnergyFromPower(NetBatteryPower_W); 
            }
        }

        private double? _batteryToLoad = null;
        public double BatteryToLoad_W { get { return _batteryToLoad ?? BaseInterval.BatteryToLoad_W; }}

        private double _batteryToGrid_W;
        public double BatteryToGrid_W 
        { 
            get { return _batteryToGrid_W; }
            set
            {
                _batteryToGrid_W = value;               
            }
        }

        public bool Sold { get; set; } = false;

        internal EnergySaleInterval(EnergyInterval baseInterval)
        {
            BaseInterval = baseInterval;
        }

        // When intervals have energy sold, the sold amount comes from available solar and the battery
        // Sales in one interval affect the start battery capacity in following intervals
        // This method is used to adjust intervals, filling in with solar where solar is still available
        internal double AdjustStartEndCharge(double newStartCharge)
        {
            // Battery charge change in this interval
            double deltaIntervalCharge = BatteryEndCharge_kWh - BatteryStartCharge_kWh;

            BatteryStartCharge_kWh = newStartCharge;

            // Note SolarToCharge_W setter checks to over charge condition
            // That check not required here
            double initialSolarToCharge = SolarToCharge_W;
            SolarToCharge_W += SolarAvailableForSale_W;
            double solarSold = SolarToCharge_W - initialSolarToCharge;

            // Energy available from surplus solar in this interval (in kWh)
            double energyChangeFromSolar_kWh = Container.IntervalEnergyFromPower(solarSold);

            double newEndCharge  = newStartCharge + deltaIntervalCharge + energyChangeFromSolar_kWh;
            /*
            // detect too much solar applied
            if (newEndCharge > settingsInverter.Capacity)
            {
                // calc the capacity overrun
                double overCapacity = newEndCharge - settingsInverter.Capacity;
                // calc the excess solar applied
                double excessSolar = Container.IntervalPowerFromEnergy(overCapacity);
                // reduce the solar applied to the max the battery can handle
                SolarToCharge_W -= excessSolar;
                newEndCharge = settingsInverter.Capacity;
            }
            */
            

            return BatteryEndCharge_kWh;
        }
    }
}
