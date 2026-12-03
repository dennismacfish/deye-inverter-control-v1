
using Settings;


namespace InverterControlPanel.Pages
{

    public partial class PlanPage : ContentPage
    {
        PageModels.AreaSeriesPageModel pageModel;
        private bool isLoaded = false;

        public PlanPage(PageModels.AreaSeriesPageModel areaSeriecPageModel)
        {
            pageModel = areaSeriecPageModel;
            BindingContext = areaSeriecPageModel;
            InitializeComponent();

        }





    }
}