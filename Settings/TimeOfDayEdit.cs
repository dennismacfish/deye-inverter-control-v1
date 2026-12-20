using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;

namespace Settings
{
    public record class TimeOfDayEdit: INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private TimeSpan _timeOfDay;

        public TimeSpan TimeOfDay
        {
            get { return _timeOfDay; }
            set 
            {
                int minutes = (value.Minutes / MinutesResolution) * MinutesResolution;
                int hours = value.Hours % 24; 
                _timeOfDay = new TimeSpan(hours, minutes, 0); ; 
            }
        }

        [JsonIgnore]
        public string TimeOfDayAsString
        {
            get { return _timeOfDay.ToString(@"hh\:mm");  }
            set 
            {
                TimeSpan newValue;
                if (TimeSpan.TryParse(value, out newValue))
                {
                    TimeOfDay = newValue;
                }
            }
        }

        public int MinutesResolution { get; set; }

        public TimeOfDayEdit(TimeSpan timeSpan, int minutesResolution = 5)
        {
            MinutesResolution = minutesResolution;
            TimeOfDay = timeSpan;
        }

        public TimeOfDayEdit()
        {
            MinutesResolution = 5;
            _timeOfDay = new TimeSpan(0, 0, 0);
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
