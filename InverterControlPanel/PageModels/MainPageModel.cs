using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using InverterControlPanel.SignalR;
using TaranisInterfaces;
using TaranisInterfaces.InverterReadings;

namespace InverterControlPanel.PageModels
{
    public class ItemValue: ObservableObject
    {
        private string _name = "";
        private double _currentValue;
        public Brush SegmentColor { get; set; } = Brush.DarkGrey;
        public string Name 
        {
            get
            {
                return _name;
            }

            set
            {
                _name = value;  
                OnPropertyChanged();
            }
        }    
        public double CurrentValue
        {
            get
            {
                return _currentValue;
            }

            set
            {
                _currentValue = value;
                OnPropertyChanged();
            }
        }
    }



    public partial class MainPageModel : ObservableObject
    {
        private readonly ISignalRService _signalRService;

        private string _statusMessage = "";
        private InverterReading _inverterReading = new InverterReading();

        [ObservableProperty]
        public partial float? ActualBuyPrice { get; set; } = null;
        
        [ObservableProperty]
        public partial float? ActualSellPrice { get; set; }

        [ObservableProperty]
        public partial string CurrentActivityType { get; set; } = "No Activity Reported";

        [ObservableProperty]
        public partial string CurrentActivityDescription { get; set; } = "No Activity Reported";

        partial void OnActualSellPriceChanging(float? value)
        {
            if ((value ?? 0.0f) < 0.0f)
                SellPriceNegative = true;
            else
                SellPriceNegative = false;
        }

        [ObservableProperty]
        public partial bool SellPriceNegative { get; set; } = false;

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        public InverterReading InverterReading
        {
            get => _inverterReading;
            set { _inverterReading = value; OnPropertyChanged(); }
        }

        public ObservableCollection<ItemValue> ProductionValues 
        { get; set; }

        public ObservableCollection<ItemValue> ConsumptionValues
        { get; set; }

        public MainPageModel(ISignalRService signalRService)
        {
            _signalRService = signalRService;
            ProductionValues = new ObservableCollection<ItemValue>();
            ProductionValues.Add(new ItemValue() { Name = "PV", CurrentValue = 1.0, SegmentColor = Brush.Green});
            ProductionValues.Add(new ItemValue() { Name = "Dischg", CurrentValue = 1.0, SegmentColor = Brush.Blue});
            ProductionValues.Add(new ItemValue() { Name = "Import", CurrentValue = 1.0, SegmentColor = Brush.Red });

            ConsumptionValues = new ObservableCollection<ItemValue>();
            ConsumptionValues.Add(new ItemValue() { Name = "Consume", CurrentValue = 1.0, SegmentColor = Brush.Yellow });
            ConsumptionValues.Add(new ItemValue() { Name = "Chg", CurrentValue = 1.0, SegmentColor = Brush.Blue });
            ConsumptionValues.Add(new ItemValue() { Name = "Export", CurrentValue = 1.0, SegmentColor = Brush.Green });

            // Subscribe to incoming messages
            _signalRService.OnReadingReceived += (reading) =>
            {
                // MAUI UI updates must run on the Main Thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    InverterReading.CopyFrom(reading);
                    //StatusMessage = $"Readings: \n[Inverter Readings]: Grid Power = {reading.GridPower}, PV1 Power = {reading.PV1Power}";

                    
                    ProductionValues.Clear();
                    ProductionValues.Add(new ItemValue() { Name = "PV", CurrentValue = (double)reading.DayProduction, SegmentColor = Brush.Green });
                    ProductionValues.Add(new ItemValue() { Name = "Dischg", CurrentValue = (double)reading.DayDischarge, SegmentColor = Brush.Blue });
                    ProductionValues.Add(new ItemValue() { Name = "Import", CurrentValue = (double)reading.DayImport, SegmentColor = Brush.Red });

                    ConsumptionValues.Clear();
                    ConsumptionValues.Add(new ItemValue() { Name = "Consume", CurrentValue = (double)reading.DayConsumption, SegmentColor = Brush.Yellow });
                    ConsumptionValues.Add(new ItemValue() { Name = "Chg", CurrentValue = (double)reading.DayCharge, SegmentColor = Brush.Blue });
                    ConsumptionValues.Add(new ItemValue() { Name = "Export", CurrentValue = (double)reading.DayExport, SegmentColor = Brush.Green });


                    /*
                    ProductionValues[0].CurrentValue = (double)reading.DayProduction;
                    ProductionValues[1].CurrentValue = (double)reading.DayDischarge;
                    ProductionValues[2].CurrentValue = (double)reading.DayImport;
                    */

                });
            };

            _signalRService.OnPowerReadingReceived += (reading) =>
            {
                // MAUI UI updates must run on the Main Thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    InverterReading.CopyFrom(reading);
                    //StatusMessage = $"Readings: \n[Inverter Readings]: Grid Power = {reading.GridPower}, PV1 Power = {reading.PV1Power}";
                });
            };

            _signalRService.OnEnergyReadingReceived += (reading) =>
            {
                // MAUI UI updates must run on the Main Thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    InverterReading.CopyFrom(reading);
                    //StatusMessage = $"Readings: \n[Inverter Readings]: Grid Power = {reading.GridPower}, PV1 Power = {reading.PV1Power}";

                    ProductionValues.Clear();
                    ProductionValues.Add(new ItemValue() { Name = "PV", CurrentValue = (double)reading.DayProduction, SegmentColor = Brush.Green });
                    ProductionValues.Add(new ItemValue() { Name = "Dischg", CurrentValue = (double)reading.DayDischarge, SegmentColor = Brush.Blue });
                    ProductionValues.Add(new ItemValue() { Name = "Import", CurrentValue = (double)reading.DayImport, SegmentColor = Brush.Red });

                    ConsumptionValues.Clear();
                    ConsumptionValues.Add(new ItemValue() { Name = "Consume", CurrentValue = (double)reading.DayConsumption, SegmentColor = Brush.Yellow });
                    ConsumptionValues.Add(new ItemValue() { Name = "Chg", CurrentValue = (double)reading.DayCharge, SegmentColor = Brush.Blue });
                    ConsumptionValues.Add(new ItemValue() { Name = "Export", CurrentValue = (double)reading.DayExport, SegmentColor = Brush.Green });
                });
            };

            _signalRService.OnCurrentPriceRecordReceived += (prices) =>
            {
                // MAUI UI updates must run on the Main Thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    ActualBuyPrice = prices.ActualBuyPrice;
                    ActualSellPrice = -prices.ActualSellPrice;
                });
            };

            _signalRService.OnCurrentActivityReceived += (currentActivity) =>
            {
                // MAUI UI updates must run on the Main Thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    CurrentActivityDescription = currentActivity.Description;
                    CurrentActivityType = currentActivity.ActivityType.ToName();
                });
            };
        }
    }
}
