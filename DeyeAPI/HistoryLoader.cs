using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using InverterHistory;
using Settings;
using JsonArchiveManagement;
using TaranisInterfaces;
using DeyeEnergyUtilities;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace DeyeAPI
{
    
    public class HistoryLoader
    {
        private DeyeAPI.JsonAPI api;
        private JsonDevice device;

        public HistoryLoader() 
        {
            DeyeAuthorisationSettings authorisationSettings = DeyeAuthorisationSettings.LoadSettings<DeyeAuthorisationSettings>();
            DeyeServerSettings serverSettings = DeyeServerSettings.LoadSettings<DeyeServerSettings>();
            api = new DeyeAPI.JsonAPI(serverSettings.serverURL, authorisationSettings.appId, 
                authorisationSettings.appSecret);
            bool res = api.AuthorizeAccess(authorisationSettings.email, authorisationSettings.passwordHash);
            //api.GetStationList();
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

        public ReadingIntervals_Inverter<PVPowerReading, PowerReading>[] LoadRecentDays()
        {
            ReadingIntervals_Inverter<PVPowerReading, PowerReading>[] readingDays = new ReadingIntervals_Inverter<PVPowerReading, PowerReading>[10];
            readingDays[0] = LoadOneDay(DateTime.Today.AddDays(-1), IntervalType.Minute);
            readingDays[1] = LoadOneDay(DateTime.Today.AddDays(-2), IntervalType.Minute);
            readingDays[2] = LoadOneDay(DateTime.Today.AddDays(-3), IntervalType.Minute);
            readingDays[3] = LoadOneDay(DateTime.Today.AddDays(-4), IntervalType.Minute);
            readingDays[4] = LoadOneDay(DateTime.Today.AddDays(-5), IntervalType.Minute);
            readingDays[5] = LoadOneDay(DateTime.Today.AddDays(-6), IntervalType.Minute);
            readingDays[6] = LoadOneDay(DateTime.Today.AddDays(-7), IntervalType.Minute);
            readingDays[7] = LoadOneDay(DateTime.Today.AddDays(-8), IntervalType.Minute);
            readingDays[8] = LoadOneDay(DateTime.Today.AddDays(-9), IntervalType.Minute);
            readingDays[9] = LoadOneDay(DateTime.Today.AddDays(-10), IntervalType.Minute);

            return readingDays;
        }

        private ReadingIntervals_Inverter<PVPowerReading, PowerReading> LoadOneDay(DateTime date, IntervalType intervalType)
        {
            ReadingIntervals_Inverter<PVPowerReading, PowerReading>? dayReadings = LoadOneDayFromZip(date, intervalType);
            if (dayReadings is null) 
            {
                dayReadings = LoadOneDayFromDeye(date, intervalType);
            }
            return dayReadings;
        }

        private ReadingIntervals_Inverter<PVPowerReading, PowerReading>? LoadOneDayFromZip(DateTime date, IntervalType intervalType)
        {
            JsonArchiveManager archiveManager = new JsonArchiveManager("RecentHistory", null, "Day_" + date.ToString("yyyy-MM-dd"));

            List<ArchiveEntry>? archiveEntries = archiveManager.RestoreFromArchiven("Deye", device.deviceSn, typeof(InverterMeasures));
            if (archiveEntries is null || archiveEntries.Count == 0)
                return null;

            ReadingIntervals_Inverter<PVPowerReading, PowerReading> dayReadings = new ReadingIntervals_Inverter<PVPowerReading, PowerReading>(DeyeInverterType.KnownInverters[0], intervalType, date);

            foreach(ArchiveEntry entry in archiveEntries)
            {
                if (entry.Data is null)
                    continue;
                LoadMeasures(dayReadings, intervalType, (InverterMeasures)entry.Data);
            }
            return dayReadings;
        }

        private ReadingIntervals_Inverter<PVPowerReading, PowerReading> LoadOneDayFromDeye(DateTime date, IntervalType intervalType)
        {
            List<ArchiveEntry> archiveEntries = new List<ArchiveEntry>();

            ReadingIntervals_Inverter<PVPowerReading, PowerReading> dayReadings = new ReadingIntervals_Inverter<PVPowerReading, PowerReading>(DeyeInverterType.KnownInverters[0], intervalType, date);
            // Note max 5 at a time for full day minute intervals
            InverterMeasurePointType[] measurePoints =
            {
                InverterMeasurePointType.SOC,
                InverterMeasurePointType.DCPowerPV1,
                InverterMeasurePointType.DCPowerPV2,
                InverterMeasurePointType.DCPowerPV3,
                InverterMeasurePointType.UPSLoadPower
            };
            InverterMeasures measures = PartialLoadOneDayFromDeye(dayReadings, date, intervalType, measurePoints);
            archiveEntries.Add(new ArchiveEntry("Deye", device.deviceSn, typeof(InverterMeasures).Name , 0, measures));

            measurePoints = new InverterMeasurePointType[]
            {
                InverterMeasurePointType.BatteryPower,
                InverterMeasurePointType.TotalGridPower,
                // Keep the following two in the same group 
                InverterMeasurePointType.GridVoltageL1L2, 
                InverterMeasurePointType.GridCurrentL1L2,
                //
                InverterMeasurePointType.DailyGridFeedIn
            };
            measures =PartialLoadOneDayFromDeye(dayReadings, date, intervalType, measurePoints);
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

            JsonArchiveManager archiveManager = new JsonArchiveManager("RecentHistory", null,"Day_" + date.ToString("yyyy-MM-dd"));
            archiveManager.SaveIntoArchive(archiveEntries);

            return dayReadings;
        }

        private InverterMeasures PartialLoadOneDayFromDeye(ReadingIntervals_Inverter<PVPowerReading, PowerReading> dayReadings, 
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
                ReadingInterval_Inverter<PVPowerReading, PowerReading> readings = dayReadings.GetReadingsAt(interval);
                readings.HasValues = true;
                
                float gridInternalVoltage = 0.0f;
                float gridInternalCurrent = 0.0f;
                for (int j = 0; j < measurement.itemList.Length; j++)
                {
                    MeasurementPoint point = measurement.itemList[j];
                    
                    switch (point.key)
                    {
                        case InverterMeasurePointType.DailyChargingEnergy:
                            readings.EnergyReadings[(int)EnergyMeasureType.DayChg].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyDischargingEnergy:
                            readings.EnergyReadings[(int)EnergyMeasureType.DayDisChg].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyConsumption:
                            readings.EnergyReadings[(int)EnergyMeasureType.DayLoad].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyActiveProduction:
                            readings.EnergyReadings[(int)EnergyMeasureType.DayProd].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyEnergyPurchased:
                            readings.EnergyReadings[(int)EnergyMeasureType.DayImport].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.DailyGridFeedIn:
                            readings.EnergyReadings[(int)EnergyMeasureType.DayExport].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.SOC:
                            readings.SOC = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.DCPowerPV1:
                            readings.PVStringReadings[0].Reading = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.DCPowerPV2:
                            readings.PVStringReadings[1].Reading = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.DCPowerPV3:
                            readings.PVStringReadings[2].Reading = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.DCPowerPV4:
                            readings.PVStringReadings[3].Reading = (ushort)point.ValueAsLong;
                            break;
                        case InverterMeasurePointType.UPSLoadPower:
                            readings.PowerReadings[(int)PowerMeasureType.UPSPower].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.BatteryPower:
                            readings.PowerReadings[(int)PowerMeasureType.BatteryPower].Reading = point.ValueAsFloat;
                            break;
                        case InverterMeasurePointType.TotalGridPower:
                            readings.PowerReadings[(int)PowerMeasureType.GridPower].Reading = point.ValueAsFloat;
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
                    readings.PowerReadings[(int)PowerMeasureType.InternalPower].Reading = gridInternalPower;
            }
        }
    }
}
