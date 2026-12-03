using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using InverterControlPanel.SignalR;
using InverterModel;
using TaranisInterfaces;

namespace InverterControlPanel.PageModels
{ 
    public partial class AreaSeriesPageModel : ObservableObject
    {
        private readonly ISignalRService _signalRService;
        public ObservableCollection<ChartDataModel> AreaData1 { get; set; }

        public bool EnableAnimation { get; set; } = true;

        public AreaSeriesPageModel(ISignalRService signalRService)
        {
            _signalRService = signalRService;
            DateTime now = DateTime.Now;
            int i = 0;
            AreaData1 = new ObservableCollection<ChartDataModel>();

            _signalRService.OnChartDataReceived += (chartData) =>
            {
                // MAUI UI updates must run on the Main Thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    AreaData1.Clear();
                    foreach (var entry in chartData.ChartTimePoints)
                        AreaData1.Add(entry);
                    
                });
            };

            
        }
    }

}