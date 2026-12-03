using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using InverterControlPanel.SignalR;
using Settings;
using TaranisInterfaces;

namespace InverterControlPanel.PageModels;

public partial class InverterSettingsPageModel : ObservableObject
{
    private ISignalRService signalRService;

    [ObservableProperty]
    public partial SettingsInverter SettingsInverter { get; set; } = new SettingsInverter();

    public InverterSettingsPageModel(ISignalRService signalRService)
    {
        this.signalRService = signalRService;

        
    }

    public async Task GetInverterSettingsAsync()
    {
        var settings = await signalRService.GetSettingsInverterAsync();
        if (settings is null)
            return;

        SettingsInverter = new SettingsInverter(settings);

        SettingsInverter.HasChanged = false;
        
    }
}
