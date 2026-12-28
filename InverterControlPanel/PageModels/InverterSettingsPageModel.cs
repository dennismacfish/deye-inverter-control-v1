using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using InverterControlPanel.SignalR;
using Settings;
using TaranisInterfaces;

namespace InverterControlPanel.PageModels;

public partial class InverterSettingsPageModel : ObservableObject
{
    private ISignalRService signalRService;

    public ObservableComboBoxEnumValues<AdvancedPriceType> AdvancedPriceType { get; }
        = new ObservableComboBoxEnumValues<AdvancedPriceType>();

    [ObservableProperty]
    public partial SettingsInverter SettingsInverter { get; set; } = new SettingsInverter();

    public SellPriceWindow? SelectedPriceWindow { get; set; } = null;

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

    public async Task SaveSettingsInverterAsync()
    {
        var raw = new SettingsInverter_Raw(SettingsInverter);
        await signalRService.SaveSettingsInverterAsync(raw);

        SettingsInverter.HasChanged = false;
    }
}
