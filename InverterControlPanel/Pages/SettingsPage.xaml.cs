
using Settings;

namespace InverterControlPanel.Pages;

public partial class SettingsPage : ContentPage
{
    PageModels.SettingsPageModel pageModel;
    private bool isLoaded = false;

    public SettingsPage(PageModels.SettingsPageModel settingsPageModel)
	{
        pageModel = settingsPageModel;
        BindingContext = settingsPageModel;
        InitializeComponent();
		
	}

    void OnAuthorisationChanged(object sender, TextChangedEventArgs e)
    {
        pageModel.AuthChanged = true;
    }

    void OnServiceChanged(object sender, TextChangedEventArgs e)
    {
        pageModel.ServiceChanged = true;
    }

    void OnPasswordChanged(object sender, TextChangedEventArgs e)
    {
        pageModel.AuthChanged = true;
        pageModel.DeyeAuthorisationSettings.passwordHash = DeyeAuthorisationSettings.GetSha256Hash(e.NewTextValue);
    }

    void OnSaveButtonClicked(object sender, EventArgs e)
    {
        if (pageModel.AuthChanged)
        {
            pageModel.DeyeAuthorisationSettings.SaveSettings();
            pageModel.AuthChanged = false;
        }
        if (pageModel.ServiceChanged)
        {
            //pageModel.DeyeServerSettings.SaveSettings();
            pageModel.ServiceChanged = false;
        }
        
        
    }

    void OnCancelButtonClicked(object sender, EventArgs e)
    {
        pageModel.DeyeAuthorisationSettings = DeyeAuthorisationSettings.LoadSettings<DeyeAuthorisationSettings>(); 
        pageModel.AuthChanged = false;
        pageModel.ServiceChanged = false;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!isLoaded)
        {
            pageModel.AuthChanged = false;
            pageModel.ServiceChanged = false;
            isLoaded = true;
        }
        Shell.Current.Navigating += OnShellNavigating;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // Always unsubscribe when leaving to avoid leaks
        Shell.Current.Navigating -= OnShellNavigating;
    }

    private async void OnShellNavigating(object sender, ShellNavigatingEventArgs e)
    {
        // 1. Check your boolean flag for unsaved changes
        if (!pageModel.HasChanged)
            return;
        if (e.Current?.Location != null && e.CanCancel)
        {
            var def = e.GetDeferral();
            try
            {
                await DisplayAlertAsync("Warning", "You have unsaved Settings changes", "OK");              
            }
            catch (Exception ex)
            {
                // Handle or log exceptions to prevent app crash
            }
            finally
            {
                def.Complete();
            }
        }
    }

}