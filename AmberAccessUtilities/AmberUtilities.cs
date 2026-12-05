namespace AmberAccessUtilities
{
    using System.ComponentModel;
    using System.IO.Compression;
    using System.Text.Json;
    using System.Timers;
    using AmberElectricityAPI;
    using AmberElectricityAPI.Models;
    using InverterHistory;
    using JsonArchiveManagement;
    using Microsoft.Extensions.Logging;
    
    public class AmberIntervalRecord 
    {
        private IntervalRecord _intervalRecord;

        public IntervalTypeEnum IntervalType { get { return _intervalRecord.IntervalType; } }
        public DateTime StartTime { get { return _intervalRecord.NemTime.AddMinutes(-Duration); } }
        public DateTime EndTime { get { return _intervalRecord.NemTime; } }
        public int Duration { get { return _intervalRecord.Duration; } }
        public ChannelTypeEnum ChannelType { get { return _intervalRecord.ChannelType; } }
        public float Price { get { return _intervalRecord.PerKwh; } }
        public double SpotPrice { get { return _intervalRecord.SpotPerKwh; } }
        public SpikeStatusEnum SpikeStatus { get { return _intervalRecord.SpikeStatus; } }
        public TariffInfo TariffInformation { get { return _intervalRecord.TariffInformation; } }
        public PriceDescriptorEnum Descriptor { get { return _intervalRecord.Descriptor; } }

        public AmberIntervalRecord(IntervalRecord intervalRecord) 
        { 
            _intervalRecord = intervalRecord;
        }

        public IntervalRecord GetIntervalRecord()
        { return _intervalRecord; }
    }

    public record class CurrentPriceRecord
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get { return StartTime.AddMinutes(AmberUtilities.AmberResolution); } }

        public float? ActualBuyPrice { get; set; } = null;
        public float? ActualSellPrice { get; set; } = null;

        public CurrentPriceRecord(DateTime startTime)
        {
            StartTime = startTime;
        }

        public CurrentPriceRecord()
        {

        }
    }

    public record class AmberDayPrices
    {
        public DateTime PricesAsAt { get; set; }
        public ReadingInterval_Price[] PriceRecords { get; set; }

        public AmberDayPrices(DateTime date, ReadingInterval_Price[] priceRecords)
        {
            PricesAsAt = date;
            PriceRecords = priceRecords;
        }

        public AmberDayPrices()
        {          
        }
    }

    public class AmberUtilities(string apiKey, ILogger logger)
    {
        public static readonly int AmberResolution = 5;

        private AmberElectricity _amber  = null;
        
        private AmberElectricity Amber
        {
            get 
            { 
                if (_amber is null)
                    _amber = new AmberElectricity(apiKey, 0);
                return _amber;
            }
        }

        private readonly SemaphoreSlim _amberLock = new(1, 1);

        public readonly TaskCompletionSource<ReadingIntervals_Price> ReadingInterval_Price_Ready = new();
        public ReadingIntervals_Price? currentPriceRecords;
        public ReadingIntervals_Price CurrentPriceRecords 
        { 
            get
            {
                if (currentPriceRecords is null)
                    throw new Exception("CurrentPriceRecords is null");
                return currentPriceRecords;
            }
        }

        public async Task<ReadingIntervals_Price?> LoadDayPricesAsync(DateTime dateTime)
        {
            // Allocate room for 2 days as we retrieve as much as possible from the 
            // following day
            ReadingInterval_Price[] dayPrices = new ReadingInterval_Price[288 * 2];

            ReadingIntervals_Price rec = new ReadingIntervals_Price(TaranisInterfaces.IntervalType.FiveMinute, dateTime.Date);
            rec.Intervals = dayPrices;

            int intervalCount = dayPrices.Length;
            bool success;
            (intervalCount, success) = await LoadAmberPricesAsync(rec, dateTime);

            Array.Resize(ref dayPrices, intervalCount);
            rec.Intervals = dayPrices;
            
            bool firstTime = currentPriceRecords is null;
            currentPriceRecords = rec;
            if (firstTime)
                ReadingInterval_Price_Ready.SetResult(rec);
            return rec;
        }

        private async Task<(int, bool)> LoadAmberPricesAsync(ReadingIntervals_Price priceRecords,  DateTime dateTimeIn)
        {
            ReadingInterval_Price[] dayPrices = priceRecords.Intervals;

            bool complete = false;
            DateTime useDate = dateTimeIn.Date;
            int targetIndex = ((int)dateTimeIn.TimeOfDay.TotalMinutes) / AmberResolution;
            if (targetIndex > 0)
                targetIndex += 288; // Add 1 day to ensure we have 1 day beyondthe target index available
            int maxIndex = -1;
            int cycleCount = 0;
            while (!complete)
            {
                IntervalRecord[]? records = null;
                await _amberLock.WaitAsync();
                try
                {
                    (records, string httpStatusCode) = Amber.GetSitePrices(useDate.Date, useDate.Date.AddDays(1), AmberResolution);
                }
                catch (Exception e)
                {
                    throw new AmberNotAvailableException("Amber.GetSitePrices failed at: " + DateTime.Now.ToString(), e);
                }
                finally
                {
                    _amberLock.Release();
                }
                if (records is null)
                {
                    return (0, false);
                }

                for (int i = 0; i < records.Length; i++)
                {
                    IntervalRecord record = records[i];
                    if (record.NemTime > DateTime.Now && record.NemTime.AddMinutes(-5) <= DateTime.Now)
                        logger.LogInformation("AmberUtilities.LoadAmberPricesAsync - DateChange: {record}", record);
                    
                    int index = (((int)(record.NemTime - dateTimeIn.Date).TotalMinutes) - record.Duration) / AmberResolution;

                    int completedDuration = 0;
                    try
                    {
                        // Note most forecast / future intervals are 30 minutes long
                        // We normalise his into 5 minute intervals for consistency with the actual price intervals
                        while (completedDuration < record.Duration && index < dayPrices.Length)
                        {
                            completedDuration += AmberResolution;
                            if (dayPrices[index] is null)
                            {
                                dayPrices[index] = new ReadingInterval_Price();
                                dayPrices[index].index = index;
                                dayPrices[index].Container = priceRecords;
                            }
                            if (index > maxIndex)
                                maxIndex = index;
                            ReadingInterval_Price dayPrice = dayPrices[index];

                            if (record.IntervalType == IntervalTypeEnum.ActualInterval || record.IntervalType == IntervalTypeEnum.CurrentInterval)
                            {
                                switch (record.ChannelType)
                                {
                                    case ChannelTypeEnum.general:
                                        dayPrice.ActualBuyPriceRaw = PriceToShort(record.PerKwh); ;
                                        dayPrice.ActualBuySpikeStatus = record.SpikeStatus;
                                        dayPrice.ActualBuyDescriptor = record.Descriptor;
                                        break;
                                    case ChannelTypeEnum.feedIn:
                                        dayPrice.ActualSellPriceRaw = PriceToShort(record.PerKwh);
                                        dayPrice.ActualSellSpikeStatus = record.SpikeStatus;
                                        dayPrice.ActualSellDescriptor = record.Descriptor;
                                        break;
                                }
                            }
                            else if (record.IntervalType == IntervalTypeEnum.ForecastInterval)
                            {
                                switch (record.ChannelType)
                                {
                                    case ChannelTypeEnum.general:
                                        dayPrice.ForecastBuyPriceRaw = PriceToShort(
                                            record.AdvanvedPrice is null ? PriceToShort(record.PerKwh)
                                            : record.AdvanvedPrice.Predicted);
                                        dayPrice.ForecastBuySpikeStatus = record.SpikeStatus;
                                        dayPrice.ForecastBuyDescriptor = record.Descriptor;
                                        break;
                                    case ChannelTypeEnum.feedIn:
                                        dayPrice.ForecastSellPriceRaw = PriceToShort(
                                            record.AdvanvedPrice is null ? PriceToShort(record.PerKwh)
                                            : record.AdvanvedPrice.Predicted);
                                        dayPrice.ForecastSellSpikeStatus = record.SpikeStatus;
                                        dayPrice.ForecastSellDescriptor = record.Descriptor;
                                        break;
                                }
                            }
                            index++;
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "AmberUtilities.LoadAmberPricesAsync");
                    }
                }
                if (++cycleCount >= 2 || maxIndex >= targetIndex)
                    complete = true;
                else
                    useDate = useDate.AddDays(1);
            }

            for (int i = 0; i <= maxIndex; i++)
            {
                if (dayPrices[i] is null)
                {
                    logger.LogError("AmberUtilities.LoadAmberPricesAsync - Day price record is null at index " + i.ToString());
                    
                    if (i > 0)
                    {
                        // Fill in missing records with the previous record
                        // Mote index is repaired when the full ReadingIntervals_Price record is completed
                        dayPrices[i] = dayPrices[i - 1] with { };
                    }
                    else
                        throw new Exception("Day Prices unusable");
                }
            }
            return (maxIndex + 1, true);
        }

        private DateTime DateTimeToIntervalStart(DateTime timeIn)
        {
            int minutes = (int)timeIn.TimeOfDay.TotalMinutes;
            int intervalStartMinutes = (minutes / AmberResolution) * AmberResolution;
            return timeIn.Date + TimeSpan.FromMinutes(intervalStartMinutes);
        }

        private short PriceToShort(float price)
        {
            price *= 100.0f;
            if (price < short.MinValue) return short.MinValue;
            if (price > short.MaxValue) return short.MaxValue;
            return (short)Math.Round(price, MidpointRounding.AwayFromZero);
        }

        public int GetIntervalForTime(TimeSpan time)
        {
            return (int)(time.TotalMinutes / 5.0);
        }
    }

    public class AmberNotAvailableException : Exception
    {
        public AmberNotAvailableException(string message, Exception? innerException) : base(message, innerException)
        {

        }
    }
}
