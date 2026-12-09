namespace Settings
{
    using System.ComponentModel;
    using System.IO;
    using System.Runtime.CompilerServices;
    
    public class SettingState : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private bool isValid = true;
        private string message = "";

        public bool IsValid
        {
            get { return isValid; }
            set
            {
                if (value)
                    Message = "";
                SetField(ref isValid, value);
            }
        }

        public string Message
        {
            get { return message; }
            set
            {
                if (value != "")
                    IsValid = false;
                SetField(ref message, value);
            }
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
