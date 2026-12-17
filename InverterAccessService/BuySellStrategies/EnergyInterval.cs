using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Text;

namespace InverterAccessService.BuySellStrategies
{
    // EnergyInterval contains the base power and energy information derived from the 
    // energy forecast. It contains the estimated energy flows that would result from zero export to grid
    public class EnergyInterval 
    {
        public BuySellStrategy_Base Container { get; private set; }

        public DateTime StartTime
        {
            get
            {
                return Container.StartTime + TimeSpan.FromMinutes(Index * 5);
            }
        }

        public int Index { get; set; }

        //public TimeSpan StartTime { get; init; }

        public DateTime IntervalTime { get { return Container.StartTime + TimeSpan.FromMinutes(Index * 5);  } }

        //********************* Pricing -----------------------
        // Forecast Buy Price
        public double BuyPrice { get; init; }
        // Forecast Sell Price - negative is a credit to our bill; positive is a charge against our bill
        public double SellPrice { get; init; }


        //********************* Solar -----------------------
        // The amount of solar power available in watts (estimate)
        public double InitialSolarAvailable_W { get; init; }

        // Solar available but not yet allocated to either battery charging, load or grid 
        // Note that allocation to grid occurs in EnergySaleInterval which is built on to of this object
        public double SolarAvailable_W { get { return InitialSolarAvailable_W - (SolarToCharge_W + SolarToLoad_W); } }

        // The amount of solar power (in watts) being used to charge the battery
        public double SolarToCharge_W { get; private set; } = 0.0;

        // The amount of solar power (in watts) being used to supply the load
        public double SolarToLoad_W { get; private set; } = 0.0;


        //********************* Load -----------------------

        // The estimated load (in watts) 
        public double Load_W { get; init; }

        // Include internal losses in the total load calculation
        public double TotalLoad_W { get { return Load_W + PowerLoss_W; } }

        // The estimated energyloss (in watts) 
        // This is calculated from the difference between the energy input (solar + grid import + battery discharge) 
        // and the energy output (load + battery charge + grid export)
        public double PowerLoss_W { get; init; }


        //********************* Grid -----------------------

        // The amount of power (in watts) being supplied to the load from the grid
        // Grid is used when solar is insufficient and the battery has reached its minimum charge level
        public double GridToLoad_W { get; private set; } = 0.0;
        // The amount of power (in watts) being used to charge the battery from the grid
        // Grid is used to charge the battery when solar is insufficienr and the battery has reached the mandatory recharge level
        public double GridToCharge_W { get; private set; } = 0.0;


        //********************* Battery -----------------------

        public double BatteryToLoad_W { get; private set; } = 0.0;
        // Note a positive value represents the battery charging
        public double NetBatteryPower_W { get { return SolarToCharge_W + GridToCharge_W - BatteryToLoad_W; } }

        private double _batteryStartCharge = 0.0;
        // The battery capacity at the start of the interval (in kWh)
        public double BatteryStartCharge_kWh
        {
            get { return _batteryStartCharge; }
            set
            {
                if (value < 0.0)
                    _batteryStartCharge = 0.0;
                else
                    _batteryStartCharge = Math.Round(value, 3);
            }
        }

        // The battery capacity at the end of the interval (in kWh)
        public double BatteryEndCharge_kWh
        {
            get { return _batteryStartCharge + Container.IntervalEnergyFromPower(NetBatteryPower_W); }
        }

        // This is the calculated minimum battery capacity allowed at this interval
        // It represents the minimum charge at this interval that allows the battery to remain at or above the set minimum for future intervals
        public double MinBatteryCharge_kWh { get; set; }

        internal EnergyInterval(BuySellStrategy_Base container, double solarAvailable, double load, double energyLoss, double buyPrice, double sellPrice, int index)
        {
            //StartTime = startTime;
            this.Container = container;
            InitialSolarAvailable_W = solarAvailable;
            Load_W = load;
            PowerLoss_W = energyLoss;
            BuyPrice = Math.Round(buyPrice, 2);
            SellPrice = Math.Round(sellPrice, 2);
            Index = index;
        }

        // Allocate available solar to load and to charge battery when battery is below max capacity.
        // Result is each interval has an estimated battery capacity
        // and an amount of surplus solar (if any)
        internal double AllocateAvailableSolar(double inputBatteryCharge)
        {
            // inputBatteryCharge is the battery charge at the start of this interval (in kWh)
            // it is the estimated battery charge at the end of the previous interval
            // or the current battery charge for the first interval evaluated
            BatteryStartCharge_kWh = inputBatteryCharge;
            //double solarUnused_W = InitialSolarAvailable_W;
            BatteryToLoad_W = 0.0;

            // TotalLoad_W is the estimated load plus the estimated power loss in watts
            if (SolarAvailable_W >= TotalLoad_W)
            {
                SolarToLoad_W = TotalLoad_W;
                
                // Note SolarAvailable_W is auto calculated from other Solar values
                // SolarAvailable_W is auto calculated
                if (SolarAvailable_W > 0.0)
                {
                    // allocate residual solar to battery charge
                    // ensuring that the charge rate does not exceed the maximum charge rate of the battery
                    if (SolarAvailable_W > Container.SettingsInverter.MaxChargeRate)
                        SolarToCharge_W = Container.SettingsInverter.MaxChargeRate;
                    else
                        SolarToCharge_W = SolarAvailable_W;

                    if (SolarToCharge_W > 0.0)
                    {
                        // Detect amount of charge the battery can accept and limit the solar charge to that amount
                        double solarEnergyAvailable_kWh = Container.IntervalEnergyFromPower(SolarToCharge_W);
                        double batteryHeadRoom_kWh = Container.SettingsInverter.Capacity - BatteryStartCharge_kWh;

                        // Limit the battery charge to the amount of energy the battery can accept
                        double energyAvailableForBattery_kWh =
                            solarEnergyAvailable_kWh > batteryHeadRoom_kWh ? batteryHeadRoom_kWh : solarEnergyAvailable_kWh;

                        SolarToCharge_W = Container.IntervalPowerFromEnergy(energyAvailableForBattery_kWh);
                    }
                }  
            }
            else
            {
                // Allocate solar to load first, then to battery to supply the full load
                SolarToLoad_W = SolarAvailable_W;
                BatteryToLoad_W = TotalLoad_W - SolarToLoad_W;

                // battery energy being discharged for load
                double dischargeEnergy_kWh = Container.IntervalEnergyFromPower(BatteryToLoad_W);

                if ((BatteryStartCharge_kWh - dischargeEnergy_kWh) < Container.SettingsInverter.GridStartCapacity)
                {
                    // if deficitEnergy_kWh is positive, the battery discharge is more than is allowed by set limits
                    double deficitEnergy_kWh = Container.SettingsInverter.GridStartCapacity - (BatteryStartCharge_kWh - dischargeEnergy_kWh);
                    double deficitPower_W = Container.IntervalPowerFromEnergy(deficitEnergy_kWh);
                    // reduce the battery to load by the deficit amount and replace it with grid to load
                    BatteryToLoad_W -= deficitPower_W;
                    GridToLoad_W = deficitPower_W;
                }
            }

            // LogSolarAllocation();

            // This end charge becomes the start charge for the next interval
            return BatteryEndCharge_kWh;
        }

        /*
        private void LogSolarAllocation()
        {
            Console.WriteLine("************************");
            Console.WriteLine("StartTime: " + this.StartTime.Hours + ":" + this.StartTime.Minutes);
            Console.WriteLine("Interval: " + this.Index);
            Console.WriteLine("Initial Charge: " + this.BatteryStartCharge_kWh);
            Console.WriteLine("Load: " + this.Load_W);
            Console.WriteLine("Power Loss: " + this.PowerLoss_W);
            Console.WriteLine("Solar To Charge: " + this.SolarToCharge_W );
            Console.WriteLine("Solar To Load: " + this.SolarToLoad_W);
            Console.WriteLine("Battery To Load: " + this.BatteryToLoad_W);
            Console.WriteLine("Final Charge: " + this.BatteryEndCharge_kWh);
        }
        */
    }
}
