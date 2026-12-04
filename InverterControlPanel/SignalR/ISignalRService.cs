using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.SignalR.Client;
using AmberAccessUtilities;
using InverterModel;
using TaranisInterfaces;
using Settings;

namespace InverterControlPanel.SignalR
{
    public interface ISignalRService
    {
        HubConnectionState ConnectionState { get; }
        Task ConnectAsync();
        Task DisconnectAsync();
        Task SendMessageAsync(string user, string message);
        Task<SettingsTimeOfUse_Raw?> GetSettingsTimeOfUseAsync();
        Task<SettingsInverter_Raw?> GetSettingsInverterAsync();
        Task<bool> SaveSettingsInverterAsync(SettingsInverter_Raw settingsInverterRaw);
        Task<SettingsInverterControl_Raw?> GetSettingsInverterControlAsync();
        Task<bool> SaveSettingsTimeOfUseAsync(SettingsTimeOfUse_Raw touSettings);
        Task<bool> SaveSettingsInverterControlAsync(SettingsInverterControl_Raw SettingsInverterControl);
        event Action<string, string> OnMessageReceived;

        event Action<InverterReading> OnReadingReceived;
        event Action<InverterPowerReading> OnPowerReadingReceived;
        event Action<InverterEnergyReading> OnEnergyReadingReceived;
        event Action<CurrentPriceRecord> OnCurrentPriceRecordReceived;
        event Action<ChartData> OnChartDataReceived;
    }
}
