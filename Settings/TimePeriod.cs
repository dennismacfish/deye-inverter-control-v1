using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;


namespace Settings
{
    public record class TimePeriod_Raw
    {
        [JsonInclude]
        public TimeSpan startTime;
        [JsonInclude]
        public ushort controlBits;
        [JsonInclude]
        public ushort batterySOC;
        [JsonInclude]
        public ushort genBatterySOC;
        [JsonInclude]
        public ushort power;
        [JsonInclude]
        public uint periodIndex;

        public TimePeriod_Raw()
        {
        }

        public TimePeriod_Raw(TimePeriod main)
        {
            startTime = main.startTime;
            controlBits = main.controlBits;
            batterySOC = main.batterySOC;
            genBatterySOC = main.genBatterySOC;
            power = main.power;
            periodIndex = main.PeriodIndex;
        }
    }

    public record class TimePeriod : INotifyPropertyChanged
    {
        [JsonInclude]
        public TimeSpan startTime;
        [JsonInclude]
        public ushort controlBits;
        [JsonInclude]
        public ushort batterySOC;
        [JsonInclude]
        public ushort genBatterySOC;
        [JsonInclude]
        public ushort power;

        public event PropertyChangedEventHandler? PropertyChanged;

        [JsonIgnore]
        public TimeSpan StartTime
        {
            get { return startTime; }
            set
            {
                SetField(ref startTime, value);
                if (_parent is not null && !_parent.IsValidatingTimes)
                    _parent.ValidateTOUTimes();
            }
        }
        
        [JsonIgnore]
        public Settings.SettingState StartTime_State { get; set; } = new SettingState();

        [JsonIgnore]
        public TimeSpan EndTime
        {
            get
            {
                if (PeriodIndex == (SettingsTimeOfUse.DeyeTOU_Size - 1))
                    return Parent.GetTimePeriod(0).StartTime;
                else
                    return Parent.GetTimePeriod(PeriodIndex + 1).StartTime;
            }
        }
        
        [JsonIgnore]
        public ushort ControlBits { get { return controlBits; } }

        [JsonIgnore]
        public bool Sell
        {
            // Sell is indicated by bit 6
            get { return (controlBits & 0b0100_0000) == 0b0100_0000; }
            set
            {
                ushort bitVal;
                if (value)
                    // force bit 6 on without changing others
                    bitVal = (ushort)(controlBits | 0b0100_0000);
                else
                    // force bit 6 off without changing others
                    bitVal = (ushort)(controlBits & 0b1011_1111);
                SetField(ref controlBits, bitVal);
            }
        }
        [JsonIgnore]
        public bool GridCharge
        {
            // Grid Change is indicated by bit 0
            get { return (controlBits & 0x01) == 1; }
            set
            {
                ushort bitVal;
                if (value)
                    // force bit 0 on without changing others
                    bitVal = (ushort)(controlBits | 0x01);
                else
                    // force bit 0 off without changing others
                    bitVal = (ushort)(controlBits & 0b1111_1110);
                SetField(ref controlBits, bitVal);
            }
        }
        [JsonIgnore]
        public bool UseGenerator
        {
            // Use Generator is indicated by bit 1
            get { return (controlBits & 0b0010) == 2; }
            set
            {
                ushort bitVal;
                if (value)
                    // force bit 1 on without changing others
                    bitVal = (ushort)(controlBits | 0b0010);
                else
                    // force bit 1 off without changing others
                    bitVal = (ushort)(controlBits & 0b1101);
                SetField(ref controlBits, bitVal);
            }
        }
        [JsonIgnore]
        public ushort BatterySOC
        {
            get { return batterySOC; }
            set
            {
                SetField(ref batterySOC, value);
            }
        }
        [JsonIgnore]
        public ushort GenBatterySOC
        {
            get { return genBatterySOC; }
            set
            {
                SetField(ref genBatterySOC, value);
            }
        }
        [JsonIgnore]
        public ushort Power
        {
            get { return power; }
            set
            {
                SetField(ref power, value);
            }
        }

        public TimePeriod(TimeSpan startTime, SettingsTimeOfUse parent, uint myPos)
        {
            this.startTime = startTime;
            PeriodIndex = myPos;
            _parent = parent;
        }

        // Used by SignalR
        public TimePeriod()
        {
            
        }

        public TimePeriod(SettingsTimeOfUse parent, TimePeriod_Raw raw)
        {
            _parent = parent;
            startTime = raw.startTime;
            controlBits = raw.controlBits;
            batterySOC = raw.batterySOC;
            genBatterySOC = raw.genBatterySOC;
            power = raw.power;
            PeriodIndex = raw.periodIndex;
        }

        [JsonInclude]
        public uint PeriodIndex { get; set; }
        
        private SettingsTimeOfUse? _parent;
        
        [JsonIgnore]
        public SettingsTimeOfUse Parent
        { 
            get
            {
                if (_parent is null)
                    throw new Exception("TimePeriod.Parent accessed when null");
                return _parent;
            }
        }
        
        public void SetParent(SettingsTimeOfUse parent)
        {
            _parent = parent;
            PropertyChanged += _parent.OnTimePeriodPropertyChanged;
        }

        public string FormatForLogKeyDetails()
        {
            return $"StartTime: {StartTime} - EndTime {EndTime} - Sell: {Sell} - Power: {Power}W";
        }

        // Helper method to raise the event safely
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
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
