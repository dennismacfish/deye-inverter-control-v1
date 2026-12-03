using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace InverterAccessService.BuySellStrategies
{
    public record class EnergySaleInterval 
    {
        private EnergyInterval BaseInterval { get; init; }

        public DateTime StartTime
        {
            get
            {
                return BaseInterval.Container.StartTime + TimeSpan.FromMinutes(BaseInterval.Index * 5)  ;
            }
        }

        public BuySellStrategy_Base Container { get { return BaseInterval.Container;  } }

        //********************* Pricing -----------------------

        // Forecast Buy Price
        public double BuyPrice { get { return BaseInterval.BuyPrice; } }
        // Forecast Sell Price
        public double SellPrice { get { return BaseInterval.SellPrice; } }

        public double NetIncome { get { return BaseInterval.Container.IntervalEnergyFromPower(-GridPower_W) * SellPrice; } }


        //********************* Solar -----------------------

        public double InitialSolarAvailable_W { get { return BaseInterval.InitialSolarAvailable_W; } }

        public double SolarAvailable_W { get { return BaseInterval.InitialSolarAvailable_W - (SolarToCharge_W + SolarToLoad_W + SolarToGrid_W); } }

        // The amount of solar power (in watts) being used to charge the battery
        private double? _solarToCharge = null;
        public double SolarToCharge_W
        {
            get
            { return _solarToCharge ?? BaseInterval.SolarToCharge_W; }
            internal set
            {
                _solarToCharge = value;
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

        // The amount of solar power (in watts) being exported to the grid
        public double SolarToGrid_W { get; set; } = 0.0;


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
        public virtual double GridPower_W { get; private set; } = 0.0;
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
        private double? _gridToCharge = null;
        public double GridToCharge_W
        {
            get
            { return _gridToCharge ?? BaseInterval.GridToCharge_W; }
            private set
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
            get { return BatteryStartCharge_kWh + Container.IntervalEnergyFromPower(NetBatteryPower_W); }
        }

        private double? _batteryToLoad = null;
        public double BatteryToLoad_W
        {
            get
            { return _batteryToLoad ?? BaseInterval.BatteryToLoad_W; }
            private set
            {
                _batteryToLoad = value;
            }
        }

        private double _batteryToGrid_W;
        public double BatteryToGrid_W 
        { 
            get { return _batteryToGrid_W; }
            set
            {
                _batteryToGrid_W = value;               
            }
        }

        internal EnergySaleInterval(EnergyInterval baseInterval)
        {
            BaseInterval = baseInterval;
        }

        internal double AdjustStartEndCharge(double newStartCharge, Settings.SettingsInverter settingsInverter)
        {
            //double deltaStartCharge = newStartCharge - BatteryStartCharge;
            double deltaIntervalCharge = BatteryEndCharge_kWh - BatteryStartCharge_kWh;

            double energyChangeFromSolar_kWh = Container.IntervalEnergyFromPower(SolarAvailable_W);
            SolarToCharge_W += SolarAvailable_W;

            double newEndCharge  = newStartCharge + deltaIntervalCharge + energyChangeFromSolar_kWh;
            if (newEndCharge > settingsInverter.Capacity)
            {
                double overCapacity = newEndCharge - settingsInverter.Capacity;
                double excessSolar = Container.IntervalPowerFromEnergy(overCapacity);
                SolarToCharge_W -= excessSolar;
                newEndCharge = settingsInverter.Capacity;
            }

            BatteryStartCharge_kWh = newStartCharge;

            return BatteryEndCharge_kWh;
        }
    }
}
