using InverterControlPanel.SignalR;
using Settings;

namespace InverterControlPanel
{
    public partial class AppShell : Shell
    {
        private readonly ISignalRService _signalRService;

        public AppShell(ISignalRService signalRService)
        {
            InitializeComponent();
            _signalRService = signalRService;

            Routing.RegisterRoute("SettingsPage", typeof(Pages.SettingsPage));
            Routing.RegisterRoute("TimeOfUsePage", typeof(Pages.TimeOfUsePage));


            this.WidthRequest = 450; // Set the desired width for the shell
            this.HeightRequest = 450; // Set the desired height for the shell
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            try
            {
                await _signalRService.ConnectAsync();
            }
            catch (Exception ex)
            {
                // Handle or log connection failures safely here
                System.Diagnostics.Debug.WriteLine($"SignalR Connection failed: {ex.Message}");
            }
        }
    }
}
