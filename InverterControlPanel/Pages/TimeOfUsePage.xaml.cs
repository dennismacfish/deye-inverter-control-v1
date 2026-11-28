using InverterControlPanel.PageModels;
using Settings;
using Syncfusion.Maui.Picker;

namespace InverterControlPanel.Pages;

public partial class TimeOfUsePage : ContentPage
{
    PageModels.TimeOfUsePageModel pageModel;

    private SfTimePicker? _timePicker;
    private int _timePeriodIndex;

    public TimeOfUsePage(PageModels.TimeOfUsePageModel timeOfUsePageModel)
    {
        pageModel = timeOfUsePageModel;
        BindingContext = timeOfUsePageModel;
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        if (BindingContext is TimeOfUsePageModel pageModel)
        {
            // Safe execution of your async RelayCommand
            await pageModel.GetInverterTOUAsync();
            await pageModel.GetSettingsInverterControlAsync();
        }
    }

    private void OpenTimePicker(int timePeriodIndex)
    {
        _timePeriodIndex = timePeriodIndex;
        _timePicker = new SfTimePicker()
        {
            Mode = PickerMode.Dialog,
            Format = PickerTimeFormat.HH_mm,
            MinuteInterval = 5,
            IsOpen = false // Set to true if you want it to open immediately upon creation

        };
        _timePicker.SelectedTime = pageModel.TOUSettings.TimePeriods[_timePeriodIndex].StartTime;

        _timePicker.HeaderView = new PickerHeaderView
        {
            Text = "TimePicker",
            Height = 20
        };
        _timePicker.FooterView = new PickerFooterView
        {
            Height = 20,
            Background = Colors.White,
            OkButtonText = "Confirm",
            CancelButtonText = "Cancel",
            ShowOkButton = true // Control visibility if needed

        };
        _timePicker.OkButtonClicked += OnTimePickerOkButtonClicked;
        _timePicker.CancelButtonClicked += OnTimePickerCancelButtonClicked;
        _timePicker.IsOpen = true;
    }

    private void OnTimePickerOkButtonClicked(object? sender, EventArgs e)
    {
        if (_timePicker is null) return;
        if (_timePicker.SelectedTime is not null)
            pageModel.TOUSettings.TimePeriods[_timePeriodIndex].StartTime = (TimeSpan)_timePicker.SelectedTime;
        _timePicker.IsOpen = false;
        _timePicker = null;
    }

    private void OnTimePickerCancelButtonClicked(object? sender, EventArgs e)
    {
        if (_timePicker is null) return;
        _timePicker.IsOpen = false;
        _timePicker = null;
    }

    private void OnTimePicker1Tapped(object sender, EventArgs e)
    {
        // Handle your tap/click action here
        OpenTimePicker(0);
    }

    private void OnTimePicker2Tapped(object sender, EventArgs e)
    {
        // Handle your tap/click action here
        OpenTimePicker(1);
    }

    private void OnTimePicker3Tapped(object sender, EventArgs e)
    {
        // Handle your tap/click action here
        OpenTimePicker(2);
    }


    private void OnTimePicker4Tapped(object sender, EventArgs e)
    {
        // Handle your tap/click action here
        OpenTimePicker(3);
    }

    private void OnTimePicker5Tapped(object sender, EventArgs e)
    {
        // Handle your tap/click action here
        OpenTimePicker(4);
    }

    private void OnTimePicker6Tapped(object sender, EventArgs e)
    {
        // Handle your tap/click action here
        OpenTimePicker(5);
    }

    void OnCancelButtonClicked(object sender, EventArgs e)
    {

    }

    private void OnSaveButtonClicked(object sender, EventArgs e)
    {
        pageModel.SaveTOUAsync().GetAwaiter();
        pageModel.TOUSettings.HasChanged = false;
        pageModel.SaveSettingsInverterControlAsync().GetAwaiter();
        pageModel.SettingsInverterControl.HasChanged = false;
    }
}