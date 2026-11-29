using AmberAccessUtilities;
using InverterAccessService.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Core;

namespace InverterAccessService
{
    public class Program
    {
        public static void Main(string[] args)
        {
            //InverterHub.ConfigureSignalRServer();

            var builder = WebApplication.CreateBuilder(args);

            // For windows service
            builder.Host.UseWindowsService(options =>
            {
                options.ServiceName = "MyWebService";
            });


            builder.Services.AddSerilog((services, lc) => lc
                .ReadFrom.Configuration(builder.Configuration)
                .ReadFrom.Services(services));

            // Enables running as a Windows Service when launched by Windows SCM
            builder.Host.UseWindowsService(options =>
            {
                options.ServiceName = "TaranisService";
            });

            builder.WebHost.ConfigureKestrel(options =>
            {
                options.ListenAnyIP(5100); // Set your custom port here
            });
            builder.Services.AddControllers();
            builder.Services.AddSignalR(options =>
            {
                options.EnableDetailedErrors = true;
            }).AddMessagePackProtocol();
            // Creates a single connection to the Inverter and performs TCP requests 
            // for the other services here
            builder.Services.AddSingleton<SettingsService>();
            builder.Services.AddHostedService(provider => provider.GetRequiredService<SettingsService>());
            builder.Services.AddSingleton<InverterViaTCP>();
            builder.Services.AddHostedService(provider => provider.GetRequiredService<InverterViaTCP>());
            // Query Inverter current / live state information
            builder.Services.AddSingleton<QueryInverterService>();
            builder.Services.AddHostedService(provider => provider.GetRequiredService<QueryInverterService>());
            // Load Inverter history from local file system and Deye API
            builder.Services.AddSingleton<CollectInverterHistoryService>();
            builder.Services.AddHostedService(provider => provider.GetRequiredService<CollectInverterHistoryService>());
            // Build current day price actuals and forecast using Amber Electric API  - store result in locat file system
            builder.Services.AddSingleton<AmberPriceService>();
            builder.Services.AddHostedService(provider => provider.GetRequiredService<AmberPriceService>());
            // Analyse inverter history, forecast prices and current battery SOC to build optimised battery management strategy
            builder.Services.AddSingleton<InverterStrategyService>();
            builder.Services.AddHostedService(provider => provider.GetRequiredService<InverterStrategyService>());
            // Use current battery management strategy and management rules to manage inverter buy / sell operation
            builder.Services.AddHostedService<InverterControlService>();

            WebApplication? host = null;
            try
            {
                host = builder.Build();

                host.Logger.LogInformation("Taranis Application - Starting");
                InverterAccessService.Utilities.VersionInfo.LogProgramVersion(host.Logger);

                host.UseRouting();
                host.MapControllers();
                host.MapHub<InverterHub>("/inverterhub");
                host.MapGet("/", () => "Running!");

                var logger = host.Services.GetRequiredService<ILogger<NotificationController>>();
                NotificationController controller = new NotificationController(host.Services.GetRequiredService<IHubContext<InverterHub, IReceiveInverterReading>>(), logger);
                InverterHub.NotificationController = controller;

                host.Run();

                host.Logger.LogInformation("Taranis Application - Stopping");
            }
            catch(Exception e)
            {
                if (host is not null)
                    host.Logger.LogError(e, "Program - Threw Unhandled Exception");
            }
            finally
            {
                
            }

            
        }
    }
}




