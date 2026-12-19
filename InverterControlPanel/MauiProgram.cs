using InverterControlPanel.PageModels;
using InverterControlPanel.Pages;
using InverterControlPanel.SignalR;
using Microsoft.Extensions.Logging;

using Syncfusion.Maui.Core.Hosting;
namespace InverterControlPanel
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp() 
        {
            //Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JAaF1cWWhAd1p/WGJbYl1xZFdFallYTnNWSV9jS3hTfkdhWXtaeHRdRmJVU091Ww==");
            //Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JBaF5cXmRCd1p/TH5YfUNzdUVEY1ZUTXxaS1ZhSXxVd0VhW39dc31VQWNcVEd9XEc=");
            Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JCaF5cX2tCd1p/TH5YfUNzdUVEY1ZUTXxaS1ZhSXxVd0diUH9cdX1QQWZdU0R9XEQ=");
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                // Initialize the Syncfusion .NET MAUI Toolkit by adding the below line of code
                .ConfigureSyncfusionCore()
                // After initializing the Syncfusion .NET MAUI Toolkit, optionally add additional fonts
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif
            builder.Services.AddSingleton<ISignalRService, SignalRService>();

            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<MainPageModel>();
            builder.Services.AddTransient<PlanPage>();
            builder.Services.AddTransient<AreaSeriesPageModel>();
            builder.Services.AddTransient<InverterSettingsPageModel>();
            //builder.Services.AddTransient<SettingsPage>();
            builder.Services.AddTransient<SettingsPageModel>();
            //builder.Services.AddTransient<TimeOfUsePage>();
            builder.Services.AddTransient<TimeOfUsePageModel>();
            // keep AppShell registered as singleton if you want shell resolved by DI:
            builder.Services.AddSingleton<AppShell>();

            return builder.Build();
        }
    }
}
