using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;
using System.Runtime.CompilerServices;
using System.Collections.ObjectModel;

using System.ComponentModel;

namespace Settings
{
    public interface ISellPriceWindowList
    {
        public ObservableCollection<SellPriceWindow> SellPriceWindowList { get; }
    }

    public record class SellPriceWindow_Raw
    {
        [JsonInclude]
        public TimeSpan startTime;
        [JsonInclude]
        public int minutesResolution = 30;
        [JsonInclude]
        public float minSellPrice;

        public SellPriceWindow_Raw() 
        { 
        }

        public SellPriceWindow_Raw(SellPriceWindow rec) 
        {
            startTime = rec.StartTime.TimeOfDay;
            minutesResolution = rec.StartTime.MinutesResolution;
            minSellPrice = rec.MinSellPrice;
        }
    }

    public record class SellPriceWindow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public TimeOfDayEdit StartTime;

        public string StartTimeAsString
        {
            get { return StartTime.TimeOfDayAsString; }
            set 
            {
                string temp = StartTime.TimeOfDayAsString;
                StartTime.TimeOfDayAsString = value;
                SetField(ref temp, value);
            }
        }

        [JsonIgnore]
        public TimeSpan? EndTime
        {
            get
            {
                if (SellPriceWindowListContainer is null)
                    return null;
                foreach(var sellPriceWindow in SellPriceWindowListContainer.SellPriceWindowList)
                {
                    if (sellPriceWindow.StartTime.TimeOfDay > StartTime.TimeOfDay)
                        return sellPriceWindow.StartTime.TimeOfDay;
                }
                return TimeSpan.FromDays(1); ;
            }
        }

        private float minSellPrice;
        public float MinSellPrice
        {
            get { return minSellPrice; }
            set
            {
                SetField(ref minSellPrice, value);
            }
        }

        [JsonIgnore]
        public ISellPriceWindowList? SellPriceWindowListContainer { get; set; } = null;

        [JsonIgnore]
        public bool HasChanged { get; set; }

        public void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            HasChanged = true;
        }

        public SellPriceWindow()
        {
            StartTime = new TimeOfDayEdit(TimeSpan.FromDays(0), 30);
        }

        public SellPriceWindow(SellPriceWindow_Raw raw, ISellPriceWindowList sellPriceWindowListContainer) 
        {
            StartTime = new TimeOfDayEdit(raw.startTime, raw.minutesResolution);
            MinSellPrice = raw.minSellPrice;
            SellPriceWindowListContainer = sellPriceWindowListContainer;
        }

        public SellPriceWindow(TimeSpan startTime, float minSellPrice, ISellPriceWindowList sellPriceWindowListContainer,int minutesResolution = 30)
        {
            StartTime = new TimeOfDayEdit(startTime, minutesResolution);
            MinSellPrice = minSellPrice;
            SellPriceWindowListContainer = sellPriceWindowListContainer;
        }

        // Helper method to raise the event safely
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            if (propertyName != nameof(HasChanged) && SellPriceWindowListContainer is not null)
                ((SettingsInverter)SellPriceWindowListContainer!).HasChanged = true;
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
