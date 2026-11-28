using System;
using System.Collections.Generic;
using System.Text;
using InverterHistory;
using TaranisInterfaces;
using InverterAccessService.AnalysisUtilities;

namespace InverterAccessService.Utilities
{
    public class PlanDespatchManager()
    {
        public static void DespatchCurrentPlan(double battCapacity, DateTime startTime, EnergySaleInterval[] saleIntervals)
        {
            ChartData chartData = new ChartData();
            for(int i = 0; i < saleIntervals.Length; i++)
            {
                ChartDataModel entry = new ChartDataModel();
                entry.SOC = (float)(saleIntervals[i].BatteryEndCharge_kWh * 100.0 / battCapacity);
                entry.TimeOfDay = startTime.AddMinutes(i * 5);
                entry.MinBattCharge = (float)(saleIntervals[i].MinBatteryCharge_kWh * 100.0 / battCapacity);
                entry.BatteryPower = (float)(saleIntervals[i].NetBatteryPower_W / 1000.0);
                entry.BatteryToGrid = (float)(saleIntervals[i].BatteryToGrid_W / 1000.0);
                entry.BatteryToLoad = (float)(saleIntervals[i].BatteryToLoad_W / 1000.0);
                entry.SolarToLoad = (float)(saleIntervals[i].SolarToLoad_W / 1000.0);
                entry.SolarToCharge = (float)(saleIntervals[i].SolarToCharge_W / 1000.0);
                entry.SolarToGrid = (float)(saleIntervals[i].SolarToGrid_W / 1000.0);
                entry.SolarUnused = (float)(saleIntervals[i].SolarAvailable_W / 1000.0);
                entry.Load = (float)(saleIntervals[i].Load_W / 1000.0);
                entry.GridToLoad = (float)(saleIntervals[i].GridToLoad_W / 1000.0);
                entry.GridToCharge = (float)(saleIntervals[i].GridToCharge_W / 1000.0);

                chartData.ChartTimePoints.Add(entry);
            }
            Services.InverterHub.NotificationController.SendChartData(chartData).GetAwaiter().GetResult();
        }
    }
}
