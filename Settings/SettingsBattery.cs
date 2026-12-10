using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;

namespace Settings
{
    public record class SettingsBattery : SettingsBase, INotifyPropertyChanged
    {
        [JsonInclude]
        internal ushort shutdownSOC;
        [JsonInclude]
        internal ushort restartSOC;
        [JsonInclude]
        internal ushort minDischargeSOC;
        [JsonInclude]
        internal ushort gridRechargeSOC;
        [JsonInclude]
        internal ushort maxBatteryChargePower = 10000;
        [JsonInclude]
        internal ushort maxBatteryDischargePower = 10000;
        public static readonly ushort MinShutdownSOC = 15;

        public event PropertyChangedEventHandler? PropertyChanged;
        
        public SettingsBattery() : base(nameof(SettingsBattery) + ".json")
        {
            
        }

        public bool RecordIsValid()
        {
            if (!ShutdownSOC_State.IsValid)
                return false;
            if (!RestartSOC_State.IsValid)
                return false;
            if (!MinDischargeSOC_State.IsValid)
                return false;
            if (!GridRechargeSOC_State.IsValid)
                return false;

            return true;
        }

        public ushort ShutdownSOC
        {
            get { return shutdownSOC; }
            set
            {
                if (value < MinShutdownSOC)
                {
                    ShutdownSOC_State.Message = "Shutdown SOC must be at least " + MinShutdownSOC;
                    return;
                }
                if (value > 100)
                    SetField(ref shutdownSOC, (ushort)100);
                else
                    SetField(ref shutdownSOC, value);
                ShutdownSOC_State.IsValid = true;
            }
        }
        public SettingState ShutdownSOC_State = new SettingState(); 


        public ushort RestartSOC
        {
            get { return restartSOC; }
            set
            {
                if (value < ShutdownSOC)
                    RestartSOC_State.Message = "Restart SOC must be at least " + ShutdownSOC;
                else
                {
                    if (value > 100)
                        SetField(ref restartSOC, (ushort)100);
                    else
                        SetField(ref restartSOC, value);
                    RestartSOC_State.IsValid = true;
                }
            }
        }
        public SettingState RestartSOC_State = new SettingState();

        public ushort MinDischargeSOC
        {
            get { return minDischargeSOC; }
            set
            {
                if (value < ShutdownSOC)
                    MinDischargeSOC_State.Message = "Min Discharge SOC must be at least " + ShutdownSOC;
                else
                {
                    if (value > 100)
                        SetField(ref minDischargeSOC, (ushort)100);
                    else
                        SetField(ref minDischargeSOC, value);
                    MinDischargeSOC_State.IsValid = true;
                }
            }
        }
        public SettingState MinDischargeSOC_State = new SettingState();

        public ushort GridRechargeSOC
        {
            get { return gridRechargeSOC; }
            set
            {
                if (value < ShutdownSOC)
                    GridRechargeSOC_State.Message = "Grid Recharge SOC must be at least " + ShutdownSOC;
                else if (value > MinDischargeSOC)
                    GridRechargeSOC_State.Message = "Grid Recharge SOC must not exceed " + MinDischargeSOC;
                else
                {
                    if (value > 100)
                        SetField(ref gridRechargeSOC, (ushort)100);
                    else
                        SetField(ref gridRechargeSOC, value);
                    GridRechargeSOC_State.IsValid = true;
                }
            }
        }
        public SettingState GridRechargeSOC_State = new SettingState();

        public ushort MaxBatteryChargePower
        {
            get { return maxBatteryChargePower; }
            set { SetField(ref maxBatteryChargePower, value); }
        }

        public ushort MaxBatteryDischargePower
        {
            get { return maxBatteryDischargePower; }
            set { SetField(ref maxBatteryDischargePower, value); }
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
