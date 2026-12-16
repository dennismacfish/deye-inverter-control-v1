using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using InverterAccessService.BuySellStrategies;


namespace InverterAccessService.Utilities
{
    public class PlanDespatchManager()
    {
        public static void DespatchCurrentPlan(double battCapacity, DateTime startTime, EnergySaleInterval[] saleIntervals)
        {
            ChartData chartData = new();
            for(int i = 0; i < saleIntervals.Length; i++)
            {
                ChartDataModel entry = new()
                {
                    SOC = (float)(saleIntervals[i].BatteryEndCharge_kWh * 100.0 / battCapacity),
                    TimeOfDay = startTime.AddMinutes(i * 5),
                    MinBattCharge = (float)(saleIntervals[i].MinBatteryCharge_kWh * 100.0 / battCapacity),
                    BatteryPower = (float)(saleIntervals[i].NetBatteryPower_W / 1000.0),
                    BatteryToGrid = (float)(saleIntervals[i].BatteryToGrid_W / 1000.0),
                    BatteryToLoad = (float)(saleIntervals[i].BatteryToLoad_W / 1000.0),
                    SolarToLoad = (float)(saleIntervals[i].SolarToLoad_W / 1000.0),
                    SolarToCharge = (float)(saleIntervals[i].SolarToCharge_W / 1000.0),
                    SolarToGrid = (float)(saleIntervals[i].SolarToGrid_W / 1000.0),
                    SolarUnused = (float)(saleIntervals[i].SolarAvailable_W / 1000.0),
                    Load = (float)(saleIntervals[i].Load_W / 1000.0),
                    GridToLoad = (float)(saleIntervals[i].GridToLoad_W / 1000.0),
                    GridToCharge = (float)(saleIntervals[i].GridToCharge_W / 1000.0)
                };

                chartData.ChartTimePoints.Add(entry);
            }
            Services.InverterHub.NotificationController.SendChartData(chartData).GetAwaiter().GetResult();
        }
    }
}
