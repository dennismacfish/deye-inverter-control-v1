using InverterControlPanel.PageModels;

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

}