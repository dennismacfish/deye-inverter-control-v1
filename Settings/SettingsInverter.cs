using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;
using System.Runtime.CompilerServices;
using System.ComponentModel;
using TaranisInterfaces;
using System.Collections.ObjectModel;
using System.Reflection.Metadata.Ecma335;

namespace Settings
{
    public record class SettingsCoordinates(float latitude, float longitude);
    public record class SettingsInverter_Raw
    {
        [JsonInclude] 
        public float capacity;
        [JsonInclude]
        public float maxChargeRate;
        [JsonInclude]
        public float maxGridImport;
        [JsonInclude]
        public float maxGridExport;
        [JsonInclude]       
        public float maxDischargeRate;
        [JsonInclude]
        public float minSellCapacity;
        [JsonInclude]
        public float gridStartCapacity;
        [JsonInclude]
        public float gridStopCapacity;
        [JsonInclude]
        public float maxBatteryChargePower;
        [JsonInclude]
        public float maxBatteryDischargePower;
        [JsonInclude]
        public float maxSolarOutput;
        [JsonInclude]
        public ushort sellingStepPower = 2000;

        [JsonInclude]
        public float sellPriceTolerance;
        [JsonInclude]
        public float buyPriceTolerance;

        // Use the strategy module to auto sell energy to the grid
        [JsonInclude]
        public bool useAutoEnergySell { get; internal set; } = true;
        // Use the strategy module to auto buy energy from the grid
        [JsonInclude]
        public bool useAutoEnergyBuy { get; internal set; } = false;

        // The number of contiguous 5 minute intervals that are compared between forecast and current day actual
        // to calculate a moderation factor to be applied to the forecast
        [JsonInclude]
        public int solarModerationIntervals { get; internal set; } = 12;
        // Forecast values below this threshold are not used for moderation
        [JsonInclude]
        public int solarModerationThresholdPower { get; internal set; } = 100;
        [JsonInclude]
        public string amberApiKey;
        [JsonInclude]
        public int intervalDuration = 5;        
        [JsonInclude]
        public float latitude;
        [JsonInclude]
        public float longitude;

        [JsonInclude]
        public List<SellPriceWindow_Raw> sellPriceWindowList = new List<SellPriceWindow_Raw>();

        [JsonInclude]
        public AdvancedPriceType advancedPriceType;

        public SettingsInverter_Raw() 
        {
        }

        public SettingsInverter_Raw(SettingsInverter settings) 
        {
            capacity = settings.Capacity;
            maxChargeRate = settings.MaxChargeRate;
            maxGridImport = settings.MaxGridImport;
            maxGridExport = settings.MaxGridExport;
            maxDischargeRate = settings.MaxDischargeRate;
            minSellCapacity = settings.MinSellCapacity;
            gridStartCapacity = settings.GridStartCapacity;
            gridStopCapacity = settings.GridStopCapacity;
            maxBatteryChargePower = settings.MaxBatteryChargePower;
            maxBatteryDischargePower = settings.MaxBatteryDischargePower;
            maxSolarOutput = settings.MaxSolarOutput;
            sellingStepPower = settings.SellingStepPower;
            sellPriceTolerance = settings.SellPriceTolerance;
            buyPriceTolerance = settings.BuyPriceTolerance;

            useAutoEnergyBuy = settings.UseAutoEnergyBuy;
            useAutoEnergySell = settings.UseAutoEnergySell;
            solarModerationIntervals = settings.SolarModerationIntervals;
            solarModerationThresholdPower = settings.SolarModerationThresholdPower;

            amberApiKey = settings.AmberApiKey;
            intervalDuration = settings.IntervalDuration;
            latitude = settings.Coordinates.latitude;
            longitude = settings.Coordinates.longitude;

            foreach (var priceWindow in settings.SellPriceWindowList)
            {
                var rec = new SellPriceWindow_Raw(priceWindow);
                sellPriceWindowList.Add(rec);
            }
            advancedPriceType = settings.AdvancedPriceType;
        }
    }

    public record class SettingsInverter : SettingsBase, ISellPriceWindowList, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        // The maximum capacity of the battery - represents 100% SOC
        // Units are kilowatt hours (kWh)
        private float capacity;
        public float Capacity 
        {
            get { return capacity; }
            internal set
            {
                SetField(ref capacity, value);
            }
        }

        public float AutoSellThreshold { get { return Capacity * 0.99f; } }

        // The maximum charge rate in watts
        private float maxChargeRate;
        public float MaxChargeRate
        {
            get { return maxChargeRate; }
            set
            {
                SetField(ref maxChargeRate, value);
            }
        }

        // The maximumpower that can be taken from the grid in watts 
        private float maxGridImport;
        public float MaxGridImport
        {
            get { return maxGridImport; }
            set
            {
                SetField(ref maxGridImport, value);
            }
        }

        // The maximum power that can be exported to the grid in watts
        private float maxGridExport;
        public float MaxGridExport
        {
            get { return maxGridExport; }
            set
            {
                SetField(ref maxGridExport, value);
            }
        }

        // The maximum discharge rate in watts
        private float maxDischargeRate;
        public float MaxDischargeRate
        {
            get { return maxDischargeRate; }
            set
            {
                SetField(ref maxDischargeRate, value);
            }
        }

        // The lower battery capacity limit for grid export (Sell)
        // Units are kilowatt hours (kWh)
        private float minSellCapacity;
        public float MinSellCapacity
        {
            get { return minSellCapacity; }
            set
            {
                SetField(ref minSellCapacity, value);
            }
        }

        public float MinSellSOC
        {
            get { return (float)Math.Round(minSellCapacity * 100f / capacity, 1); }
            set
            {
                MinSellCapacity = (float)Math.Round(value * capacity / 100f, 1);
            }
        }

        // The battery capacity at which power is imported from the grid (Buy)
        // to prevent further battery discharge
        // Units are kilowatt hours (kWh)
        private float gridStartCapacity;
        public float GridStartCapacity
        {
            get { return gridStartCapacity; }
            set
            {
                SetField(ref gridStartCapacity, value);
            }
        }

        public float GridStartSOC
        {
            get { return (float)Math.Round(gridStartCapacity * 100f / capacity, 1); }
            set
            {
                GridStartCapacity = (float)Math.Round(value * capacity / 100f, 1);
            }
        }

        // The battery capacity at which power import from the grid stops
        // Units are kilowatt hours (kWh)
        private float gridStopCapacity;
        public float GridStopCapacity
        {
            get { return gridStopCapacity; }
            set
            {
                SetField(ref gridStopCapacity, value);
            }
        }

        public float GridStopSOC
        {
            get { return (float)Math.Round(gridStopCapacity * 100f / capacity, 1); }
            set
            {
                GridStopCapacity = (float)Math.Round(value * capacity / 100f, 1);
            }
        }

        private float maxBatteryChargePower;
        public float MaxBatteryChargePower
        {
            get { return maxBatteryChargePower; }
            internal set
            {
                SetField(ref maxBatteryChargePower, value);
            }
        }

        private float maxBatteryDischargePower;
        public float MaxBatteryDischargePower
        {
            get { return maxBatteryDischargePower; }
            set
            {
                SetField(ref maxBatteryDischargePower, value);
            }
        }

        // Min allowed Feed-In price for battery export in cents 
        public float MinSellPrice
        {
            get 
            {
                DateTime now = DateTime.Now;
                if (SellPriceWindowList.Count == 1)
                    return SellPriceWindowList[0].MinSellPrice;

                foreach (var sellPriceWindow in SellPriceWindowList)
                {
                    // entries are ordered by start time, so the first entry with a start time less than now is the current window
                    if (now.TimeOfDay >= sellPriceWindow.StartTime.TimeOfDay && now.TimeOfDay < sellPriceWindow.EndTime)
                        return sellPriceWindow.MinSellPrice;
                }
                return 1.0f;
            }
        }

        private float maxSolarOutput;
        public float MaxSolarOutput
        {
            get { return maxSolarOutput; }
            set
            {
                SetField(ref maxSolarOutput, value);
            }
        }

        private ushort sellingStepPower;
        public ushort SellingStepPower
        {
            get { return sellingStepPower; }
            set { SetField(ref sellingStepPower, value); }
        }

        private float buyPriceTolerance;
        public float BuyPriceTolerance
        {
            get { return buyPriceTolerance; }
            set { SetField(ref buyPriceTolerance, value); }
        }

        private float sellPriceTolerance;
        public float SellPriceTolerance
        {
            get { return sellPriceTolerance; }
            set { SetField(ref sellPriceTolerance, value); }
        }

        private bool useAutoEnergySell = true;
        public bool UseAutoEnergySell
        {
            get { return useAutoEnergySell; }
            set { SetField(ref useAutoEnergySell, value); }
        }

        // Use the strategy module to auto buy energy from the grid
        private bool useAutoEnergyBuy = false;
        public bool UseAutoEnergyBuy
        {
            get { return useAutoEnergyBuy; }
            set { SetField(ref useAutoEnergyBuy, value); }
        }

        // The number of contiguous intervals that are compared between forecast and current day actual
        // to calculate a moderation factor to be applied to the forecast
        private int solarModerationIntervals = 12;
        public int SolarModerationIntervals
        {
            get { return solarModerationIntervals; }
            set { SetField(ref solarModerationIntervals, value); }
        }
        // Forecast values below this threshold are not used for moderation
        private int solarModerationThresholdPower = 100;
        public int SolarModerationThresholdPower
        {
            get { return solarModerationThresholdPower; }
            set { SetField(ref solarModerationThresholdPower, value); }
        }

        private string amberApiKey;

        public string AmberApiKey
        {
            get { return amberApiKey; }
            set { SetField(ref amberApiKey, value); }
        }

        private int intervalDuration = 5;
        public int IntervalDuration
        {
            get { return intervalDuration; }
            set
            {
                SetField(ref intervalDuration, value);
            }
        }

        [JsonIgnore]
        public int IntervalCount { get { return 24 * 60 / intervalDuration; } }

        public SettingsCoordinates Coordinates { get; set; }


        private ObservableCollection<SellPriceWindow> sellPriceWindowList;
        public ObservableCollection<SellPriceWindow> SellPriceWindowList 
        { 
            get { return sellPriceWindowList; }
            set
            {
                sellPriceWindowList = value;
                foreach(var entry in sellPriceWindowList)
                {
                    entry.SellPriceWindowListContainer = this;
                }
            }
        }

        private AdvancedPriceType advancedPriceType;

        public AdvancedPriceType AdvancedPriceType
        {
            get { return advancedPriceType; }
            set 
            {
                SetField(ref advancedPriceType, value);
            }
        }

        private bool hasChanged = false;
        [JsonIgnore]
        public bool HasChanged
        {
            get { return hasChanged; }
            set
            {
                if (hasChanged != value)
                {
                    hasChanged = value;
                    OnPropertyChanged();
                }
            }
        }

        public void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            HasChanged = true;
        }

        public SettingsInverter() : base(nameof(SettingsInverter) + ".json")
        {
            Capacity = 30.0f;
            MaxChargeRate = 10000.0f;
            MaxGridImport = 12000.0f;
            MaxGridExport = 9000.0f;
            MaxDischargeRate = 10000.0f;
            MinSellCapacity = 10.0f;
            GridStartCapacity = 5.0f;
            GridStopCapacity = 8.0f;
            MaxSolarOutput = 13000;

            MaxBatteryChargePower = 9000f;
            MaxBatteryDischargePower = 11000f;
            SellingStepPower = 2000;
            BuyPriceTolerance = 1.5f;
            SellPriceTolerance = 0.75f;

            IntervalDuration = 5;
            AmberApiKey = "";
            Coordinates = new SettingsCoordinates( 0.0f, 0.0f);

            sellPriceWindowList = new ObservableCollection<SellPriceWindow>();
            // Default min sell price is 1.0 cents
            sellPriceWindowList.Add(new SellPriceWindow(TimeSpan.FromHours(0), 1.0f, this));

            AdvancedPriceType = AdvancedPriceType.Predicted;

            //PropertyChanged += OnPropertyChanged;

        }

        public SettingsInverter(SettingsInverter_Raw raw) : base(nameof(SettingsInverter) + ".json")
        {
            Capacity = raw.capacity;
            MaxChargeRate = raw.maxChargeRate;
            MaxGridImport = raw.maxGridImport;
            MaxGridExport = raw.maxGridExport;
            MaxDischargeRate = raw.maxDischargeRate;
            MinSellCapacity = raw.minSellCapacity;
            GridStartCapacity = raw.gridStartCapacity;
            GridStopCapacity = raw.gridStopCapacity;
            MaxSolarOutput = raw.maxSolarOutput;
            MaxBatteryChargePower = raw.maxBatteryChargePower;
            MaxBatteryDischargePower = raw.maxBatteryDischargePower;
            SellingStepPower = raw.sellingStepPower;
            SellPriceTolerance = raw.sellPriceTolerance;
            BuyPriceTolerance = raw.buyPriceTolerance;

            UseAutoEnergySell = raw.useAutoEnergySell;
            UseAutoEnergyBuy = raw.useAutoEnergyBuy;
            SolarModerationIntervals = raw.solarModerationIntervals;
            SolarModerationThresholdPower = raw.solarModerationThresholdPower;

            AmberApiKey = raw.amberApiKey;
            IntervalDuration = raw.intervalDuration;
            Coordinates = new SettingsCoordinates(raw.latitude, raw.longitude);

            sellPriceWindowList = new ObservableCollection<SellPriceWindow>();

            foreach(var sellPriceWindowRaw in raw.sellPriceWindowList)
            {
                sellPriceWindowList.Add(new SellPriceWindow(sellPriceWindowRaw, this));
            }

            AdvancedPriceType = raw.advancedPriceType;

            //PropertyChanged += OnPropertyChanged;
        }

        public void AddSellPriceWindow(SellPriceWindow? newPriceWindow = null)
        {
            if (newPriceWindow is null)
                newPriceWindow = new SellPriceWindow();
            SellPriceWindowList.Add(newPriceWindow);
            //SellPriceWindowList.Sort((x, y) => x.StartTime.CompareTo(y.StartTime));
            OnPropertyChangedByMethod(nameof(SellPriceWindowList));
        }

        // Helper method to raise the event safely
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            if (propertyName != nameof(HasChanged))
                HasChanged = true;
        }

        protected void OnPropertyChangedByMethod(string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            if (propertyName != nameof(HasChanged))
                HasChanged = true;
        }

        // Helper method to reduce boilerplate code in setters
        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
