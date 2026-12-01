using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using EnergyUtilities;
using ModbusUtilities;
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
        public bool touActive = false;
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
            touActive = main.touActive;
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
        [JsonInclude]
        public bool touActive = false;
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
            touActive = raw.touActive;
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

        protected override void ExtractModbusValues(RegisterRangeForGroupId registerRange)
        {
            foreach (RegisterAttributesAndValues register in registerRange.RegisterList)
            {
                if (register.IsSecondWordPlaceHolder)
                    continue;
                ModbusRegisterAttributes inverterRegister = register.ModbusRegister;

                double? value = RegisterAttributesAndValues.GetRegisterValue(register, registerRange);
                if (value is null) continue;

                switch (inverterRegister.AttributeType)
                {
                    case InverterAttributeType.SystemWorkMode:
                        systemWorkMode = (ushort)value;
                        break;
                    case InverterAttributeType.SolarSellEnable:
                        solarSellEnabled = (ushort)value;
                        break;
                    case InverterAttributeType.MaxSellPower:
                        maxSellPower = (ushort)value;
                        break;
                    case InverterAttributeType.TOUSellingControl:
                        touSellingControl = (ushort)value;
                        break;
                    case InverterAttributeType.TOUTime1:
                        TimePeriods[0].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime2:
                        TimePeriods[1].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime3:
                        TimePeriods[2].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime4:
                        TimePeriods[3].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime5:
                        TimePeriods[4].startTime = TimeSpanFromTouTime((ushort)value);
                        break;
                    case InverterAttributeType.TOUTime6:
                        TimePeriods[5].startTime = TimeSpanFromTouTime((ushort)value);
                        break;

                    case InverterAttributeType.TOUBatSOCTime1:
                        TimePeriods[0].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime2:
                        TimePeriods[1].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime3:
                        TimePeriods[2].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime4:
                        TimePeriods[3].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime5:
                        TimePeriods[4].batterySOC = (ushort)value;
                        break;
                    case InverterAttributeType.TOUBatSOCTime6:
                        TimePeriods[5].batterySOC = (ushort)value;
                        break;

                    case InverterAttributeType.TOUCtlBitsTime1:
                        TimePeriods[0].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime2:
                        TimePeriods[1].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime3:
                        TimePeriods[2].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime4:
                        TimePeriods[3].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime5:
                        TimePeriods[4].controlBits = (ushort)value;
                        break;
                    case InverterAttributeType.TOUCtlBitsTime6:
                        TimePeriods[5].controlBits = (ushort)value;
                        break;

                    case InverterAttributeType.TOUPowerTime1:
                        TimePeriods[0].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime2:
                        TimePeriods[1].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime3:
                        TimePeriods[2].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime4:
                        TimePeriods[3].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime5:
                        TimePeriods[4].power = (ushort)value;
                        break;
                    case InverterAttributeType.TOUPowerTime6:
                        TimePeriods[5].power = (ushort)value;
                        break;

                }
            }
        }

        public override RegisterRangeForGroupId[] StoreModbusValues()
        {
            var groupIds = GetAttributeGroups();
            RegisterRangeForGroupId[] registerRanges = new RegisterRangeForGroupId[groupIds.Length];
            for(int j = 0; j < groupIds.Length; j++)
            {
                var registerRange = new RegisterRangeForGroupId(DeyeModbus.DeyeRegisters, groupIds[j]);
                registerRanges[j] = registerRange;

                for(int i = 0; i < registerRange.RegisterList.Count; i++)
                {
                    RegisterAttributesAndValues register = registerRange.RegisterList[i];
                    if (register.IsSecondWordPlaceHolder)
                        continue;
                    ModbusRegisterAttributes inverterRegister = register.ModbusRegister;
                    ushort value = 0; ;
                    switch (inverterRegister.AttributeType)
                    {
                        case InverterAttributeType.SystemWorkMode:
                            value = systemWorkMode;
                            break;
                        case InverterAttributeType.SolarSellEnable:
                            value  = solarSellEnabled;
                            break;
                        case InverterAttributeType.MaxSellPower:
                            value = maxSellPower;
                            break;

                        case InverterAttributeType.TOUSellingControl:
                            value = touSellingControl;
                            break;

                        case InverterAttributeType.TOUTime1:
                            value = TouTimeFromTimeSpan(TimePeriods[0].startTime); 
                            break;
                        case InverterAttributeType.TOUTime2:
                            value = TouTimeFromTimeSpan(TimePeriods[1].startTime);
                            break;
                        case InverterAttributeType.TOUTime3:
                            value = TouTimeFromTimeSpan(TimePeriods[2].startTime);
                            break;
                        case InverterAttributeType.TOUTime4:
                            value = TouTimeFromTimeSpan(TimePeriods[3].startTime);
                            break;
                        case InverterAttributeType.TOUTime5:
                            value = TouTimeFromTimeSpan(TimePeriods[4].startTime);
                            break;
                        case InverterAttributeType.TOUTime6:
                            value = TouTimeFromTimeSpan(TimePeriods[5].startTime);
                            break;

                        case InverterAttributeType.TOUBatSOCTime1:
                            value = TimePeriods[0].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime2:
                            value = TimePeriods[1].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime3:
                            value = TimePeriods[2].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime4:
                            value = TimePeriods[3].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime5:
                            value = TimePeriods[4].batterySOC;
                            break;
                        case InverterAttributeType.TOUBatSOCTime6:
                            value = TimePeriods[5].batterySOC;
                            break;

                        case InverterAttributeType.TOUCtlBitsTime1:
                            value = TimePeriods[0].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime2:
                            value = TimePeriods[1].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime3:
                            value = TimePeriods[2].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime4:
                            value = TimePeriods[3].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime5:
                            value = TimePeriods[4].controlBits;
                            break;
                        case InverterAttributeType.TOUCtlBitsTime6:
                            value = TimePeriods[5].controlBits;
                            break;

                        case InverterAttributeType.TOUPowerTime1:
                            value = TimePeriods[0].power;
                            break;
                        case InverterAttributeType.TOUPowerTime2:
                            value = TimePeriods[1].power;
                            break;
                        case InverterAttributeType.TOUPowerTime3:
                            value = TimePeriods[2].power;
                            break;
                        case InverterAttributeType.TOUPowerTime4:
                            value = TimePeriods[3].power;
                            break;
                        case InverterAttributeType.TOUPowerTime5:
                            value = TimePeriods[4].power;
                            break;
                        case InverterAttributeType.TOUPowerTime6:
                            value = TimePeriods[5].power;
                            break;
                        default:
                            break;
                    }
                    register.CurrentValue = value;
                }
            }
            return registerRanges;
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

        public SettingsTimeOfUse CreateCopy()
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

        public bool TOUActive
        {
            get { return touActive; }
            set
            {
                SetField(ref touActive, value);
            }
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

        private TimeSpan TimeSpanFromTouTime(ushort touTime)
        {
            int hours = touTime / 100;
            int minutes = touTime % 100;
            return TimeSpan.FromHours(hours, minutes);
        }

        private ushort TouTimeFromTimeSpan(TimeSpan time)
        {
            ushort hours = (ushort)time.Hours;
            ushort minutes = (ushort)time.Minutes;
            return (ushort)(hours*100+minutes);
        }


        public static AttributeGroupId[] GetAttributeGroups()
        {
            AttributeGroupId[] attributeGroupIds = new AttributeGroupId[1];
            //attributeGroupIds[0] = AttributeGroupId.InverterConfig;
            attributeGroupIds[0] = AttributeGroupId.TOUConfig;

            return attributeGroupIds;
        }
    }

    
}
