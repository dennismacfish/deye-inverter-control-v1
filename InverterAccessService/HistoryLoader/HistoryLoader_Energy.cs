using System;
using System.Collections.Generic;
using System.Text;
using DeyeAPI;
using JsonArchiveManagement;
using Settings;
using TaranisInterfaces;
using InverterAccessService.InverterHistory;

namespace InverterAccessService.HistoryLoader
{
    public class HistoryLoader_Energy : HistoryLoaderBase<ReadingIntervals_Inverter>
    {
        private IInverterType inverterType;
        private JsonAPI api;
        private JsonDevice device;
        private string amberApiKey;

        public HistoryLoader_Energy(IInverterType inverterType, int historyDays, string amberApiKey,  ILogger logger) : base(historyDays, IntervalType.Minute, logger)
        {
            this.inverterType = inverterType;
            this.amberApiKey = amberApiKey;
            DeyeAuthorisationSettings authorisationSettings = DeyeAuthorisationSettings.LoadSettings<DeyeAuthorisationSettings>();
            DeyeServerSettings serverSettings = DeyeServerSettings.LoadSettings<DeyeServerSettings>();
            api = new DeyeAPI.JsonAPI(serverSettings.serverURL, authorisationSettings.appId,
                authorisationSettings.appSecret);
            bool res = api.AuthorizeAccess(authorisationSettings.email, authorisationSettings.passwordHash);

            JsonDeviceList list = api.GetStationDeviceList(62400214);
            JsonDevice? dev = null;
            for (int i = 0; i < list.deviceListItems.Length; i++)
            {
                dev = list.deviceListItems[i];
                if (dev.deviceType == DeviceType.Inverter)
                {
                    device = dev;
                    break;
                }
            }
            if (dev is null)
                throw new Exception("No inverter found in device list");
            device = dev; ;
        }

        protected override ReadingIntervals_Inverter? LoadOneDayFromZip(DateTime date)
        {
            JsonArchiveManager archiveManager = new JsonArchiveManager("RecentHistory", null, "Day_Energy_" + date.ToString("yyyy-MM-dd"));

            List<ArchiveEntry>? archiveEntries = archiveManager.RestoreFromArchiven("Deye", device.deviceSn, typeof(InverterMeasures));
            if (archiveEntries is null || archiveEntries.Count == 0)
                return null;

            ReadingIntervals_Inverter dayReadings = new ReadingIntervals_Inverter(inverterType, intervalType, date);

            foreach (ArchiveEntry entry in archiveEntries)
            {
                if (entry.Data is null)
                    continue;             
                LoadMeasures(dayReadings, intervalType, (InverterMeasures)entry.Data);
            }

            archiveEntries = archiveManager.RestoreFromArchiven("Amber", "prices", typeof(ReadingInterval_Price[]));
            if (archiveEntries is not null && archiveEntries.Count == 1)
            {
                ReadingInterval_Price[]? dayPrices = null;
                dayPrices = (ReadingInterval_Price[]?)archiveEntries[0].Data;
                if (dayPrices is not null)
                    AddPricesToEnergy(dayPrices, dayReadings.Intervals);
            }

            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("HistoryLoader_Energy.LoadOneDayFromZip Loaded Date: {date}", dayReadings.StartTime.DateTime);
            return dayReadings;
        }

        protected override ReadingIntervals_Inverter? LoadOneDayFromSource(DateTime date, bool autoSave = true)
        {
            HistoryLoader_Price priceLoader = new HistoryLoader_Price(amberApiKey, logger);
            ReadingIntervals_Price dayPrices = priceLoader.LoadOneDay(date, false, true);

            List<ArchiveEntry> archiveEntries = new List<ArchiveEntry>();

            ReadingIntervals_Inverter dayReadings = new ReadingIntervals_Inverter(inverterType, intervalType, date);
            // Note max 5 at a time for full day minute intervals
            InverterMeasurePointType[] measurePoints =
            {
                InverterMeasurePointType.BatteryPower,               
                InverterMeasurePointType.DCPowerPV1,
                InverterMeasurePointType.DCPowerPV2,
                InverterMeasurePointType.DCPowerPV3,
                InverterMeasurePointType.UPSLoadPower
            };
            InverterMeasures measures = PartialLoadOneDayFromDeye(dayReadings, date, intervalType, measurePoints);
            archiveEntries.Add(new ArchiveEntry("Deye", device.deviceSn, typeof(InverterMeasures).Name, 0, measures));

            measurePoints = new InverterMeasurePointType[]
            {
                InverterMeasurePointType.SOC,
                InverterMeasurePointType.TotalGridPower,
                // Keep the following two in the same group 
                InverterMeasurePointType.GridVoltageL1L2,
                InverterMeasurePointType.GridCurrentL1L2,
                //
                InverterMeasurePointType.DailyGridFeedIn
            };
            measures = PartialLoadOneDayFromDeye(dayReadings, date, intervalType, measurePoints);
            archiveEntries.Add(new ArchiveEntry("Deye", device.deviceSn, typeof(InverterMeasures).Name, 1, measures)); ;

            measurePoints = new InverterMeasurePointType[]
            {
                InverterMeasurePointType.DailyChargingEnergy,
                InverterMeasurePointType.DailyDischargingEnergy,
                InverterMeasurePointType.DailyConsumption,
                InverterMeasurePointType.DailyActiveProduction,
                InverterMeasurePointType.DailyEnergyPurchased
            };
            measures = PartialLoadOneDayFromDeye(dayReadings, date, intervalType, measurePoints);
            archiveEntries.Add(new ArchiveEntry("Deye", device.deviceSn, typeof(InverterMeasures).Name, 2, measures));
            archiveEntries.Add(new ArchiveEntry("Amber", "prices", typeof(ReadingInterval_Price[]).Name, null, dayPrices.Intervals));

            if (autoSave)
            {
                JsonArchiveManager archiveManager = new JsonArchiveManager("RecentHistory", null, "Day_Energy_" + date.ToString("yyyy-MM-dd"));
                archiveManager.SaveIntoArchive(archiveEntries);
            }

            AddPricesToEnergy(dayPrices.Intervals, dayReadings.Intervals);

            if (logger.IsEnabled(LogLevel.Trace))
                logger.LogTrace("HistoryLoader_Energy.LoadOneDayFromSource Loaded Date: {date}", dayReadings.StartTime.DateTime);
            return dayReadings;
        }

        private static void AddPricesToEnergy(ReadingInterval_Price[] priceIntervals, ReadingInterval_Inverter[] energyIntervals)
        {
            for (int i = 0; i < priceIntervals.Length; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    energyIntervals[i * 5 + j].BuyPrice = priceIntervals[i].ActualBuyPrice ?? priceIntervals[i].ForecastBuyPrice;
                    energyIntervals[i * 5 + j].SellPrice = priceIntervals[i].ActualSellPrice ?? priceIntervals[i].ForecastSellPrice;
                }
            }
        }

        private InverterMeasures PartialLoadOneDayFromDeye(ReadingIntervals_Inverter dayReadings,
            DateTime date, IntervalType intervalType, InverterMeasurePointType[] measurePoints)
        {
            InverterMeasures inverterMeasures = api.GetDeviceHistoryRaw(device.deviceSn, device.deviceType, date, measurePoints);
            LoadMeasures(dayReadings, intervalType, inverterMeasures);

            return inverterMeasures;
        }

        private void LoadMeasures(ReadingIntervals_Inverter dayReadings, IntervalType intervalType, InverterMeasures inverterMeasures)
        {
            for (int i = 0; i < inverterMeasures.dataList.Length; i++)
            {
                Measurement measurement = inverterMeasures.dataList[i];
                IntervalDateTime time = new IntervalDateTime(measurement.Time, intervalType);
                int interval = time.GetInterval(dayReadings.StartTime.DateTime);
                ReadingInterval_Inverter readings = dayReadings.GetReadingsAt(interval);
                readings.HasValues = true;

                float gridInternalVoltage = 0.0f;
                float gridInternalCurrent = 0.0f;
                for (int j = 0; j < measurement.itemList.Length; j++)
                {
                    MeasurementPoint point = measurement.itemList[j];

                    switch (point.key)
                    {
                        case InverterMeasurePointType.DailyChargingEnergy:
                            if (dayReadings.DayChgIndex == -1) break;
                            readings.EnergyReadings[dayReadings.DayChgIndex].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyDischargingEnergy:
                            if (dayReadings.DayDisChgIndex == -1) break;
                            readings.EnergyReadings[dayReadings.DayDisChgIndex].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyConsumption:
                            if (dayReadings.DayLoadIndex == -1) break;
                            readings.EnergyReadings[dayReadings.DayLoadIndex].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyActiveProduction:
                            if (dayReadings.DayProdIndex == -1) break;
                            readings.EnergyReadings[dayReadings.DayProdIndex].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyEnergyPurchased:
                            if (dayReadings.DayImportIndex == -1) break;
                            readings.EnergyReadings[dayReadings.DayImportIndex].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyGridFeedIn:
                            if (dayReadings.DayExportIndex == -1) break;
                            readings.EnergyReadings[dayReadings.DayExportIndex].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.SOC:
                            readings.SOC = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.DCPowerPV1:
                            if (dayReadings.PVPowerCount == 0) break;
                            readings.PVStringReadings[0].Reading = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.DCPowerPV2:
                            if (dayReadings.PVPowerCount < 2) break;
                            readings.PVStringReadings[1].Reading = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.DCPowerPV3:
                            if (dayReadings.PVPowerCount < 3) break;
                            readings.PVStringReadings[2].Reading = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.DCPowerPV4:
                            if (dayReadings.PVPowerCount < 4) break;
                            readings.PVStringReadings[3].Reading = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.UPSLoadPower:
                            if (dayReadings.UpsPowerIndex == -1) break;
                            readings.PowerReadings[dayReadings.UpsPowerIndex].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.BatteryPower:
                            if (dayReadings.BatteryPowerIndex == -1) break;
                            readings.PowerReadings[dayReadings.BatteryPowerIndex].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.TotalGridPower:
                            if (dayReadings.GridPowerIndex == -1) break;
                            readings.PowerReadings[dayReadings.GridPowerIndex].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.GridVoltageL1L2:
                            gridInternalVoltage = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.GridCurrentL1L2:
                            gridInternalCurrent = point.ValueAsFloat;
                            break;
                        default:
                            throw new Exception($"Unhandled measurement point type: {point.key}");
                    }
                }
                float gridInternalPower = gridInternalVoltage * gridInternalCurrent;
                if (gridInternalPower != 0.0f)
                {
                    if (dayReadings.InternalPowerIndex >= 0)
                        readings.PowerReadings[dayReadings.InternalPowerIndex].Reading = gridInternalPower;
                }
            }
        }
    }
}
