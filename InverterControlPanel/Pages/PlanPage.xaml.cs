
using Settings;


namespace InverterControlPanel.Pages
{

    public partial class PlanPage : ContentPage
    {
        PageModels.AreaSeriesViewModel pageModel;
        private bool isLoaded = false;

        public PlanPage(PageModels.AreaSeriesViewModel areaSeriecPageModel)
        {
            pageModel = areaSeriecPageModel;
            BindingContext = areaSeriecPageModel;
            InitializeComponent();

        }





    }
}