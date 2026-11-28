using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using InverterControlPanel.SignalR;
using Settings;
using TaranisInterfaces;



namespace InverterControlPanel.PageModels;

public partial class TimeOfUsePageModel : ObservableObject
{
    public ObservableComboBoxEnumValues<DeyeSystemWorkMode> SystemWorkMode { get; } 
        = new ObservableComboBoxEnumValues<DeyeSystemWorkMode>();

    [ObservableProperty]
    public partial SettingsTimeOfUse TOUSettings { get; set; } = new SettingsTimeOfUse();
    [ObservableProperty]
    public partial SettingsInverterControl SettingsInverterControl { get; set; } = new SettingsInverterControl();
    

    private bool touLoadedFromInverter = false;

    public ISignalRService signalRService;

    public TimeOfUsePageModel (ISignalRService signalRService )
	{
        this.signalRService = signalRService;

        TOUSettings = GetDefaultTOU();
    }

    private SettingsTimeOfUse GetDefaultTOU()
    {
        TimeSpan[] startTimes = new TimeSpan[6];
        startTimes[0] = TimeSpan.FromHours(0);
        startTimes[1] = TimeSpan.FromHours(6);
        startTimes[2] = TimeSpan.FromHours(10);
        startTimes[3] = TimeSpan.FromHours(15);
        startTimes[4] = TimeSpan.FromHours(19);
        startTimes[5] = TimeSpan.FromHours(21);

        return new SettingsTimeOfUse(startTimes);
    }

    public async Task GetInverterTOUAsync()
    {
        var settings = await signalRService.GetSettingsTimeOfUseAsync();
        if (settings is null)
            return;

        TOUSettings = new SettingsTimeOfUse(settings);
        
        TOUSettings.HasChanged = false;
        touLoadedFromInverter = true;
    }

    public async Task GetSettingsInverterControlAsync()
    {
        var settings = await signalRService.GetSettingsInverterControlAsync();
        if (settings is null)
            return;

        SettingsInverterControl = new SettingsInverterControl(settings);

        SettingsInverterControl.HasChanged = false;
    }

    public async Task SaveTOUAsync()
    {
        if (touLoadedFromInverter)
        {
            var raw = new SettingsTimeOfUse_Raw(TOUSettings);
            await signalRService.SaveSettingsTimeOfUseAsync(raw);
        }
    }

    public async Task SaveSettingsInverterControlAsync()
    {
        var raw = new SettingsInverterControl_Raw(SettingsInverterControl);
        await signalRService.SaveSettingsInverterControlAsync(raw);
    }
}