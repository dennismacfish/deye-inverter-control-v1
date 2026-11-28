using InverterControlPanel;
using InverterControlPanel.SignalR;

using Microsoft.Extensions.DependencyInjection;

namespace InverterControlPanel
{
    public partial class App : Application
    {
        private readonly ISignalRService _signalRService;

        // Inject AppShell and your Singleton Service directly here
        public App(AppShell appShell, ISignalRService signalRService)
        {
            InitializeComponent();
            _signalRService = signalRService;

            // Assign the DI-resolved shell instance
            MainPage = appShell;

        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // Resolve the DI-injected MainPage
            //var mainPage = _serviceProvider.GetRequiredService<MainPage>();

            // Create the window and set dimensions
            var window = new Window(MainPage)
            {
                Width = 800,
                Height = 700,
                MinimumWidth = 600,
                MinimumHeight = 400
            };

            return window;
        }

        protected override async void OnSleep()
        {
            await _signalRService.DisconnectAsync();
        }

        protected override async void OnResume()
        {
            await _signalRService.ConnectAsync();
        }


    }

}