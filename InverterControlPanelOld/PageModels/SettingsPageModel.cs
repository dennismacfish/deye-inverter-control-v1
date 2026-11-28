using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using InverterControlPanel.SignalR;
using InverterModel;
using Settings;

namespace InverterControlPanel.PageModels
{
    public partial class SettingsPageModel : ObservableObject
    {
        [ObservableProperty]
        public partial DeyeAuthorisationSettings DeyeAuthorisationSettings { get; set;  }

        [ObservableProperty]
        public partial DeyeServerSettings DeyeServerSettings { get; set; }

        
        public bool HasChanged {  get { return AuthChanged || ServiceChanged; } }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasChanged))]
        public partial bool AuthChanged { get; set; } = false;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasChanged))]
        public partial bool ServiceChanged { get; set; } = false;

        [ObservableProperty]
        public partial string Password { get; set; } = "";

        [ObservableProperty]
        public partial TimeSpan Time1
        {
            get;
            set;
        }


        public SettingsPageModel()
        {
            DeyeAuthorisationSettings = DeyeAuthorisationSettings.LoadSettings<DeyeAuthorisationSettings>();
            DeyeServerSettings = DeyeServerSettings.LoadSettings<DeyeServerSettings>();
            AuthChanged = false;
            ServiceChanged = false;

            Time1 = TimeSpan.FromHours(12);
        }

        
    }
}
