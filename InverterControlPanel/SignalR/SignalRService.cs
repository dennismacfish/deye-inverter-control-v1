using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using Settings;
using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using TaranisInterfaces.InverterReadings;

namespace InverterControlPanel.SignalR
{
    public class SignalRService : ISignalRService
    {
        private readonly HubConnection _hubConnection;
        public event Action<string, string> OnMessageReceived;

        public event Action<InverterReading> OnReadingReceived;

        public event Action<InverterPowerReading> OnPowerReadingReceived;

        public event Action<InverterEnergyReading> OnEnergyReadingReceived;
        public event Action<CurrentPriceRecord> OnCurrentPriceRecordReceived;
        public event Action<ChartData> OnChartDataReceived;

        public HubConnectionState ConnectionState => _hubConnection.State;

        public SignalRService()
        {

            // Replace with your actual server URL. 
            // Note: Use actual IP address (e.g., "http://10.0.2.2:5000" for Android Emulator) instead of localhost.
            string hubUrl = "http://localhost:5100/inverterHub";
            //string hubUrl = "http://192.168.10.166:5100/inverterHub";

            _hubConnection = new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .WithAutomaticReconnect() // Handles automatic reconnection drops gracefully
                .ConfigureLogging(logging =>
                {
                    // Sends logs to Visual Studio's Debug Output window
                    logging.AddDebug();

                    // Set Trace level specifically for SignalR categories to avoid noise
                    logging.AddFilter("Microsoft.AspNetCore.SignalR", LogLevel.Trace);
                    logging.AddFilter("Microsoft.AspNetCore.Http.Connections", LogLevel.Trace);
                })
                .Build();

            // Listen for messages pushed from the server's hub
            _hubConnection.On<string, string>("ReceiveMessage", (user, message) =>
            {
                OnMessageReceived?.Invoke(user, message);
            });

            _hubConnection.On<InverterReading>("ReceiveInverterReadings", (reading) =>
            {
                OnReadingReceived?.Invoke(reading);
            });

            _hubConnection.On<InverterPowerReading>("ReceiveInverterPowerReadings", (reading) =>
            {
                OnPowerReadingReceived?.Invoke(reading);
            });

            _hubConnection.On<InverterEnergyReading>("ReceiveInverterEnergyReadings", (reading) =>
            {
                OnEnergyReadingReceived?.Invoke(reading);
            });

            _hubConnection.On<CurrentPriceRecord>("ReceiveCurrentPrices", (price) =>
            {
                OnCurrentPriceRecordReceived?.Invoke(price);
            });

            _hubConnection.On<ChartData>("ReceiceChartData", (chartData) =>
            {
                OnChartDataReceived?.Invoke(chartData);
            });
        }    

        public async Task ConnectAsync()
        {
            if (_hubConnection.State == HubConnectionState.Disconnected)
            {
                await _hubConnection.StartAsync();
            }
        }

        public async Task DisconnectAsync()
        {
            if (_hubConnection.State != HubConnectionState.Disconnected)
            {
                await _hubConnection.StopAsync();
            }
        }

        public async Task SendMessageAsync(string user, string message)
        {
            if (_hubConnection.State == HubConnectionState.Connected)
            {
                // Invokes the server-side hub method named "SendMessage"
                await _hubConnection.InvokeAsync("SendMessage", user, message);
            }
        }

        public async Task<SettingsTimeOfUse_Raw?> GetSettingsTimeOfUseAsync()
        {
            if (_hubConnection.State == HubConnectionState.Connected)
            {
                // Invokes the server-side hub method named "SendMessage"
                return await _hubConnection.InvokeAsync<SettingsTimeOfUse_Raw?>("GetSettingsTimeOfUseAsync");
            }
            return null;
        }

        public async Task<SettingsInverter_Raw?> GetSettingsInverterAsync()
        {
            if (_hubConnection.State == HubConnectionState.Connected)
            {
                // Invokes the server-side hub method named "SendMessage"
                return await _hubConnection.InvokeAsync<SettingsInverter_Raw?>("GetSettingsInverterAsync");
            }
            return null;
        }

        public async Task<bool> SaveSettingsInverterAsync(SettingsInverter_Raw settingsInverter)
        {
            return await _hubConnection.InvokeAsync<bool>("SaveSettingsInverterAsync", settingsInverter);
        }

        public async Task<SettingsInverterControl_Raw?> GetSettingsInverterControlAsync()
        {
            if (_hubConnection.State == HubConnectionState.Connected)
            {
                // Invokes the server-side hub method named "SendMessage"
                return await _hubConnection.InvokeAsync<SettingsInverterControl_Raw?>("GetSettingsInverterControlAsync");
            }
            return null;
        }

        public async Task<bool> SaveSettingsTimeOfUseAsync(SettingsTimeOfUse_Raw touSettings)
        {
            return await _hubConnection.InvokeAsync<bool>("SaveSettingsTimeOfUseAsync", touSettings);
        }

        public async Task<bool> SaveSettingsInverterControlAsync(SettingsInverterControl_Raw settingsInverterControl)
        {
            return await _hubConnection.InvokeAsync<bool>("SaveSettingsInverterControlAsync", settingsInverterControl);
        }
    }

}
