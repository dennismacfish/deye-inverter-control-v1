using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace Settings
{
    public record class SettingsInverterControl_Raw
    {
        // Use the strategy module to auto sell energy to the grid
        public bool useAutoEnergySell { get; internal set; } = true;
        // Use the strategy module to auto buy energy from the grid
        public bool useAutoEnergyBuy { get; internal set; } = false;

        // The number of contiguous 5 minute intervals that are compared between forecast and current day actual
        // to calculate a moderation factor to be applied to the forecast
        public int solarModerationIntervals { get; internal set; } = 12;
        // Forecast values below this threshold are not used for moderation
        public int solarModerationThresholdPower { get; internal set; } = 100;

        public SettingsInverterControl_Raw()
        {            
        }

        public SettingsInverterControl_Raw(SettingsInverterControl main)
        {
            useAutoEnergyBuy = main.UseAutoEnergyBuy;
            useAutoEnergySell = main.UseAutoEnergySell;
            solarModerationIntervals = main.SolarModerationIntervals;
            solarModerationThresholdPower = main.SolarModerationThresholdPower;
        }
    }

    public record class SettingsInverterControl : SettingsBase, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        // Use the strategy module to auto sell energy to the grid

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

        
        public bool HasChanged { get; set; }
        
        public void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            HasChanged = true;
        }

        public SettingsInverterControl() : base(nameof(SettingsInverterControl) + ".json")
        {           
        }

        public SettingsInverterControl(SettingsInverterControl_Raw raw) : base(nameof(SettingsInverterControl) + ".json")
        {
            useAutoEnergySell = raw.useAutoEnergySell;
            UseAutoEnergyBuy = raw.useAutoEnergyBuy;
            SolarModerationIntervals = raw.solarModerationIntervals;
            SolarModerationThresholdPower = raw.solarModerationThresholdPower;
            PropertyChanged += OnPropertyChanged;
        }

        // Helper method to raise the event safely
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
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
