using InverterControlPanel.PageModels;
using Settings;

namespace InverterControlPanel.Pages;

public partial class InverterSettingsPage : ContentPage
{
    PageModels.InverterSettingsPageModel pageModel;

    public InverterSettingsPage(PageModels.InverterSettingsPageModel inverterSettingsPageModel)
	{
        pageModel = inverterSettingsPageModel;
        BindingContext = pageModel;
        InitializeComponent();
	}

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        if (BindingContext is InverterSettingsPageModel pageModel)
        {
            // Safe execution of your async RelayCommand
            await pageModel.GetInverterSettingsAsync();
        }
    }

    private void OnAddButtonClicked(object sender, EventArgs e)
    {
        pageModel.SettingsInverter.AddSellPriceWindow();
        
        pageModel.SettingsInverter.HasChanged = true;
    }

    private void OnRemoveButtonClicked(object sender, EventArgs e)
    {
        if (pageModel.SelectedPriceWindow is null)
            return;
        pageModel.SettingsInverter.SellPriceWindowList.Remove(pageModel.SelectedPriceWindow);
        
        pageModel.SettingsInverter.HasChanged = true;
    }

    private void OnSaveButtonClicked(object sender, EventArgs e)
    {
        pageModel.SaveSettingsInverterAsync().GetAwaiter();
        pageModel.SettingsInverter.HasChanged = false;
    }

    private void OnCancelButtonClicked(object sender, EventArgs e)
    {
        if (BindingContext is InverterSettingsPageModel pageModel)
        {
            // Safe execution of your async RelayCommand
            pageModel.GetInverterSettingsAsync().GetAwaiter();
            pageModel.SettingsInverter.HasChanged = false;
        }
    }
}