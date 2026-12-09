using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using TaranisInterfaces;

namespace Settings
{
    public record class SettingsTimeOfUse_Raw
    {
        [JsonInclude]
        public bool useAutoBuyAndSell = false;
        [JsonInclude]
        public ushort systemWorkMode = 0;
        [JsonInclude]
        public ushort solarSellEnabled = 0;
        [JsonInclude]
        public ushort maxSellPower = 0;
        [JsonInclude]
        public ushort touSellingControl = 0;
        [JsonInclude]
        public TimePeriod_Raw[] TimePeriods { get; set; } = new TimePeriod_Raw[SettingsTimeOfUse.DeyeTOU_Size];

        // Following used by SignalR
        public SettingsTimeOfUse_Raw()
        {
        }

        public SettingsTimeOfUse_Raw(SettingsTimeOfUse main)
        {
            useAutoBuyAndSell = main.useAutoBuyAndSell;
            systemWorkMode = main.systemWorkMode;
            solarSellEnabled = main.solarSellEnabled;
            maxSellPower = main.maxSellPower;
            
            touSellingControl = main.touSellingControl;

            for (int i = 0; i < TimePeriods.Length; i++)
                TimePeriods[i] = new TimePeriod_Raw(main.TimePeriods[i]);
        }
    }

    public record class SettingsTimeOfUse : SettingsBase, INotifyPropertyChanged
    {
        public static readonly int DeyeTOU_Size = 6;

        public event PropertyChangedEventHandler? PropertyChanged;

        [JsonInclude]
        public bool useAutoBuyAndSell = true;
        [JsonInclude]
        public ushort systemWorkMode = 0;
        [JsonInclude]
        public ushort solarSellEnabled = 0;
        [JsonInclude]
        public ushort maxSellPower = 0;
        
        public bool TOUActive
        {
            get
            {
                return (touSellingControl | 0x1) != 0;
            }
            set
            {
                if (value)
                    touSellingControl |= 0x1;
                else
                    touSellingControl &= 0xFFFE;
                OnPropertyChanged();
            }
        }
        
        public bool TOUMondayActive
        {
            get
            {
                return (touSellingControl | 0x2) != 0;
            }
            set
            {
                if (value)
                    touSellingControl |= 0x2;
                else
                    touSellingControl &= 0xFFFD;
                OnPropertyChanged();
            }
        }
        
        public bool TOUTuesdayActive
        {
            get
            {
                return (touSellingControl | 0x4) != 0;
            }
            set
            {
                if (value)
                    touSellingControl |= 0x4;
                else
                    touSellingControl &= 0xFFFB;
                OnPropertyChanged();
            }
        }
        
        public bool TOUWednesdayActive
        {
            get
            {
                return (touSellingControl | 0x8) != 0;
            }
            set
            {
                if (value)
                    touSellingControl |= 0x8;
                else
                    touSellingControl &= 0xFFF7;
                OnPropertyChanged();
            }
        }
        
        public bool TOUThursdayActive
        {
            get
            {
                return (touSellingControl | 0x10) != 0;
            }
            set
            {
                if (value)
                    touSellingControl |= 0x10;
                else
                    touSellingControl &= 0xFFEF;
                OnPropertyChanged();
            }
        }
        
        public bool TOUFridayActive
        {
            get
            {
                return (touSellingControl | 0x20) != 0;
            }
            set
            {
                if (value)
                    touSellingControl |= 0x20;
                else
                    touSellingControl &= 0xFFDF;
                OnPropertyChanged();
            }
        }
        
        public bool TOUSaturdayActive
        {
            get
            {
                return (touSellingControl | 0x40) != 0;
            }
            set
            {
                if (value)
                    touSellingControl |= 0x40;
                else
                    touSellingControl &= 0xFFBF;
                OnPropertyChanged();
            }
        }
        
        public bool TOUSundayActive
        {
            get
            {
                return (touSellingControl | 0x80) != 0;
            }
            set
            {
                if (value)
                    touSellingControl |= 0x80;
                else
                    touSellingControl &= 0xFF7F;
                OnPropertyChanged();
            }
        }

        [JsonInclude]
        public ushort touSellingControl = 0;

        [JsonInclude]
        public bool UseAutoBuyAndSell
        {
            get { return useAutoBuyAndSell; }
            set
            {
                if (useAutoBuyAndSell != value)
                {
                    useAutoBuyAndSell = value;
                    OnPropertyChanged();
                }
            }
        }

        [JsonInclude]
        public TimePeriod[] TimePeriods { get; set; } = new TimePeriod[DeyeTOU_Size];

        [JsonIgnore]
        internal bool IsValidatingTimes { get; private set; } = false;

        private bool hasChanged = false;
        [JsonIgnore]
        public bool HasChanged 
        { 
            get { return hasChanged; }
            set
            {
                if (hasChanged != value )
                {
                    hasChanged = value;
                    OnPropertyChanged();
                }
            }
        }

        [JsonIgnore]
        public DeyeSystemWorkMode SystemWorkMode
        {
            get { return (DeyeSystemWorkMode)systemWorkMode; }
            set 
            { 
                if (systemWorkMode != (ushort)value)
                {
                    systemWorkMode = (ushort)value;
                    OnPropertyChanged(); 
                }
            }
        }

        [JsonIgnore]
        public ushort MaxSellPower
        {
            get { return maxSellPower; }
            set
            {
                if (maxSellPower != value)
                {
                    maxSellPower = value;
                    OnPropertyChanged(); 
                }
            }
        }

        [JsonIgnore]
        public bool SolarSellEnabled
        {
            get { return solarSellEnabled == 1; }
            set
            {
                if (SolarSellEnabled != value)
                {
                    if (value)
                        solarSellEnabled = 1;
                    else
                        solarSellEnabled = 0;
                    OnPropertyChanged(); 
                }
            }
        }

        public SettingsTimeOfUse() : base(nameof(SettingsTimeOfUse) + ".json")
        {
            for (uint i = 0; i < DeyeTOU_Size; i++)
            {
                TimePeriods[i] = new TimePeriod(TimeSpan.Zero, this, i);
                TimePeriods[i].PropertyChanged += OnTimePeriodPropertyChanged;
            }
        }

        public SettingsTimeOfUse(SettingsTimeOfUse_Raw raw) : base(nameof(SettingsTimeOfUse) + ".json")
        {
            useAutoBuyAndSell = raw.useAutoBuyAndSell;
            systemWorkMode = raw.systemWorkMode;
            solarSellEnabled = raw.solarSellEnabled;
            maxSellPower = raw.maxSellPower;
            
            touSellingControl = raw.touSellingControl;

            for (int i = 0; i < TimePeriods.Length; i++)
            {
                TimePeriods[i] = new TimePeriod(this, raw.TimePeriods[i]);
                TimePeriods[i].PropertyChanged += OnTimePeriodPropertyChanged;
            }
        }

        public SettingsTimeOfUse(TimeSpan[] startTimes) : base(nameof(SettingsTimeOfUse) + ".json")
        {
            if (startTimes.Length != DeyeTOU_Size)
                throw new ArgumentException("Deye TOU requires 6 time periods to fill 24 hours");
            if (!CheckStartTimes(startTimes))
                throw new ArgumentException("Invalid StartTime list - times must represent times on a day, Times can wrap.");
            for (uint i = 0; i < DeyeTOU_Size; i++)
            {
                TimePeriods[i] = new TimePeriod(startTimes[i], this, i);
                TimePeriods[i].PropertyChanged += OnTimePeriodPropertyChanged;
            }
        }

        public void OnTimePeriodPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            HasChanged = true;
        }

        public string FormatForLogKeyDetails()
        {
            return $"UseAutoBuyAndSell: {UseAutoBuyAndSell} - SystemWorkMode: {SystemWorkMode.ToString()} - SolarSellEnabled: {SolarSellEnabled} - "
                + $"MaxSellPower: {MaxSellPower}W - TOUActive: {TOUActive}";
        }

        public static TimeSpan[] DetaultTimePeriods
        {
            get
            {
                TimeSpan[] periods = new TimeSpan[DeyeTOU_Size];
                periods[0] = new TimeSpan(0, 0, 0);
                periods[1] = new TimeSpan(4, 0, 0);
                periods[2] = new TimeSpan(8, 0, 0);
                periods[3] = new TimeSpan(12, 0, 0);
                periods[4] = new TimeSpan(16, 0, 0);
                periods[5] = new TimeSpan(20, 0, 0);

                return periods;
            }
        }

        internal bool CheckStartTimes(TimeSpan[] startTimes)
        {
            for (uint i = 0; i < SettingsTimeOfUse.DeyeTOU_Size; i++)
            {
                // Must represent an offset from midnight on a day - it is a time of day
                if (startTimes[i].TotalMinutes >= TimeSpan.MinutesPerDay)
                    return false;
                if (i < (SettingsTimeOfUse.DeyeTOU_Size - 1)
                && startTimes[i].TotalMinutes >= startTimes[i + 1].TotalMinutes)
                    return false;
            }
            return true;
        }

        

        public (int, TimePeriod) GetTimePeriodFor(DateTime timeOfDay)
        {
            TimeSpan[] adjustedStartTimes = new TimeSpan[DeyeTOU_Size];
            TimeSpan[] adjustedEndTimes = new TimeSpan[DeyeTOU_Size];
            bool hasShiftedTimes;
            
            int lastIndex;
            if (TimePeriods[0].StartTime > TimePeriods[DeyeTOU_Size - 1].StartTime)
            {
                adjustedStartTimes[DeyeTOU_Size - 1] = TimePeriods[DeyeTOU_Size - 1].StartTime;
                adjustedEndTimes[DeyeTOU_Size - 1] = TimePeriods[0].StartTime;
                hasShiftedTimes = true;
                lastIndex = DeyeTOU_Size - 2;
            }
            else
            {
                adjustedStartTimes[0] = TimePeriods[0].StartTime;
                adjustedEndTimes[0] = TimePeriods[1].StartTime;
                hasShiftedTimes = false;
                lastIndex = DeyeTOU_Size - 1;
            }

            for (int i = 0; i <= lastIndex; i++)
            {
                adjustedStartTimes[i] = TimePeriods[i].StartTime;
                if (i < DeyeTOU_Size - 1)
                    adjustedEndTimes[i] = TimePeriods[i + 1].StartTime;
                else
                {
                    adjustedEndTimes[i] = TimePeriods[0].StartTime;
                    if (adjustedEndTimes[i] == TimeSpan.Zero)
                        adjustedEndTimes[i] = TimeSpan.FromDays(1);
                }                
            }

            TimeSpan offsetTime = timeOfDay.TimeOfDay;

            if (hasShiftedTimes)
            {
                if (offsetTime >= adjustedStartTimes[0] || offsetTime < adjustedEndTimes[0])
                    return (0, TimePeriods[0]);
            }

            for (int i = 0; i < DeyeTOU_Size; i++)
            {
                if (offsetTime >=  adjustedStartTimes[i] && offsetTime < adjustedEndTimes[i])
                    return (i, TimePeriods[i]);
            }
            throw new Exception("Internal Error - Cannot locate requested TOU interval for " + timeOfDay.ToString());
        }

        public virtual SettingsTimeOfUse CreateCopy()
        {
            var copy = this with { };

            for (int i = 0; i < TimePeriods.Length; i++)
            {
                copy.TimePeriods[i] = TimePeriods[i] with { };
                copy.TimePeriods[i].SetParent(copy);
            }
            return copy;
        }

        internal void ValidateTOUTimes()
        {
            IsValidatingTimes = true;
            TimeSpan[] adjustedStartTimes = new TimeSpan[DeyeTOU_Size];
            TimeSpan[] adjustedEndTimes = new TimeSpan[DeyeTOU_Size];
            for (int i = 0; i < DeyeTOU_Size; i++)
            {
                var time = TimePeriods[i].StartTime;

                int days = time.Days;
                int hours = time.Hours;
                int minutes = time.Minutes;
                int minutesAdjusted = ((int)((((double)minutes) + 2.5) / 5.0) * 5);
                TimePeriods[i].StartTime_State.Message = "OK";
                if (minutesAdjusted != minutes)
                {
                    TimePeriods[i].StartTime_State.Message = "OK - Minutes are in increments of 5";
                    TimePeriods[i].StartTime = new TimeSpan(hours, minutesAdjusted, 0);
                }
            }

            for (int i = 0; i < DeyeTOU_Size; i++)
            {
                adjustedStartTimes[i] = TimePeriods[i].StartTime;

                if (i < DeyeTOU_Size - 1)
                    adjustedEndTimes[i] = TimePeriods[i+1].StartTime;
                else
                    adjustedEndTimes[i] = TimePeriods[0].StartTime + TimeSpan.FromDays(1);
            }

            TimeSpan offsetTime = TimePeriods[0].StartTime;

            for (int i = 0; i < DeyeTOU_Size; i++)
            {
                if (TimePeriods[i].StartTime < offsetTime)
                {
                    adjustedStartTimes[i] += TimeSpan.FromDays(1);
                    adjustedEndTimes[i] += TimeSpan.FromDays(1);
                }
                
            }
       
            for (int i = 0; i < (DeyeTOU_Size - 1); i++)
            {
                if (adjustedStartTimes[i] >= adjustedStartTimes[i + 1])
                {
                    TimePeriods[i].StartTime_State.Message = "Time sequence error - Times must be ascending";
                    TimePeriods[i + 1].StartTime_State.Message = "Time sequence error - Times must be ascending";
                }
            }
            IsValidatingTimes = false;
        }

        public TimePeriod GetTimePeriod(uint index)
        {
            if (index >= DeyeTOU_Size)
                throw new Exception("Requested TOU for index " + index + " out of range");
            return TimePeriods[index];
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

        protected TimeSpan TimeSpanFromTouTime(ushort touTime)
        {
            int hours = touTime / 100;
            int minutes = touTime % 100;
            return TimeSpan.FromHours(hours, minutes);
        }

        protected ushort TouTimeFromTimeSpan(TimeSpan time)
        {
            ushort hours = (ushort)time.Hours;
            ushort minutes = (ushort)time.Minutes;
            return (ushort)(hours*100+minutes);
        }


        
    }

    
}
