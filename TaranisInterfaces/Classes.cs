using System;
using System.Collections.Generic;
using System.Text;
using System.Collections.ObjectModel;


namespace TaranisInterfaces
{
    public record class BuySellActivity
    {
        public BuySellType ActivityType { get; set; }
        public string Description { get; set; }
        public float Power { get; set; }

        public BuySellActivity()
        {
            ActivityType = BuySellType.NoActivity;
            Description = "No Activity Specified";
            Power = 0.0f;
        }

        public BuySellActivity(BuySellType activityType = BuySellType.NoActivity, string description = "No Activity Specified", float power = 0.0f)
        {
            ActivityType = activityType;
            Description = description;
            Power = power;
        }
    }


    public record class CurrentPriceRecord
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get { return StartTime.AddMinutes(Resolution); } }

        public double Resolution { get; set; } 

        public float? ActualBuyPrice { get; set; } = null;
        public float? ActualSellPrice { get; set; } = null;

        public CurrentPriceRecord()
        {

        }

        public CurrentPriceRecord(DateTime startTime)
        {
            StartTime = startTime;
        }

        public CurrentPriceRecord(double resolution = 5.0)
        {
            Resolution = resolution;
        }
    }
    public record class ChartData
    {
        public ObservableCollection<ChartDataModel> ChartTimePoints { get; set; }

        public ChartData()
        {
            ChartTimePoints = new ObservableCollection<ChartDataModel>();
        }
    }

    public record class ChartDataModel
    {
        public DateTime TimeOfDay { get; set; }
        public float SOC { get; set; }
        public float MinBattCharge { get; set; }
        public float BatteryPower { get; set; }
        public float SolarToCharge { get; set; }
        public float SolarToLoad{ get; set; }
        public float SolarToGrid { get; set; }
        public float BatteryToGrid { get; set; }
        public float BatteryToLoad { get; set; }
        public float SolarUnused { get; set; }
        public float GridToLoad { get; set; }
        public float GridToCharge { get; set; }
        public float Load { get; set; }

        public ChartDataModel()
        { }
    }

    public record class InverterControl
    {
        public bool AutoSell { get; set; }
    }

    public class ObservableComboBoxEnumValues<TEnum>: ObservableCollection<ComboBoxEnumValue<TEnum>>where TEnum : struct, Enum
    {
        public ObservableComboBoxEnumValues()
        {
            foreach (var value in Enum.GetValues<TEnum>())
                Add(new ComboBoxEnumValue<TEnum>(value));
        }
    }

    public class ComboBoxEnumValue<T> where T : struct, Enum
    {
        public int Id { get { return Convert.ToInt32(Value); } }
        public T Value { get; set; }
        public string Name { get { return Value.ToString(); } }

        public ComboBoxEnumValue(T value)
        {
            Value = value;
        }

    }
}
