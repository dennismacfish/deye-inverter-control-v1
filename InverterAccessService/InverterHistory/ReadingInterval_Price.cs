using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Text.Json.Serialization;
using AmberElectricityAPI.Models;

namespace InverterAccessService.InverterHistory
{
    public record class ReadingInterval_Price : ReadingInterval_Base<ReadingInterval_Price>
    {
        [JsonIgnore]
        public ReadingIntervals_Price Container 
        { 
            get 
            { 
                if (container is null)
                    throw new Exception("ReadingInterval_Price.Container accessed when container is still null");
                return (ReadingIntervals_Price)container; 
            } 
            set { container = value; } 
        }

        public ReadingInterval_Price(ReadingIntervals_Price container, int index) : base(container, index) 
        {
        }

        // The following is required for Json deserialization
        public ReadingInterval_Price() : base(0)
        {
        }

        // Note - prices are stored in short values to conserve memory
        // Units are hundredths of a cent / KwH
        public short? ActualBuyPriceRaw { get; set; } = null;
        [JsonIgnore]
        public float? ActualBuyPrice
        {
            get
            {
                if (ActualBuyPriceRaw is null) return null;
                return ((float)ActualBuyPriceRaw / 100.0f);
            }
        }

        public short? ActualSellPriceRaw { get; set; } = null;
        [JsonIgnore]
        public float? ActualSellPrice
        {
            get
            {
                if (ActualSellPriceRaw is null) return null;
                return ((float)ActualSellPriceRaw / 100.0f);
            }
        }

        public short? ForecastBuyPriceRaw { get; set; } = null;
        [JsonIgnore]
        public float? ForecastBuyPrice
        {
            get
            {
                if (ForecastBuyPriceRaw is null) return null;
                return ((float)ForecastBuyPriceRaw / 100.0f);
            }
        }

        public short? ForecastSellPriceRaw { get; set; } = null;
        [JsonIgnore]
        public float? ForecastSellPrice
        {
            get
            {
                if (ForecastSellPriceRaw is null) return null;
                return ((float)ForecastSellPriceRaw / 100.0f);
            }
        }

        public SpikeStatusEnum ActualBuySpikeStatus { get; set; } = SpikeStatusEnum.unknown;
        public SpikeStatusEnum ActualSellSpikeStatus { get; set; } = SpikeStatusEnum.unknown;
        public PriceDescriptorEnum ActualBuyDescriptor { get; set; } = PriceDescriptorEnum.unknown;
        public PriceDescriptorEnum ActualSellDescriptor { get; set; } = PriceDescriptorEnum.unknown;
        public SpikeStatusEnum ForecastBuySpikeStatus { get; set; } = SpikeStatusEnum.unknown;
        public SpikeStatusEnum ForecastSellSpikeStatus { get; set; } = SpikeStatusEnum.unknown;
        public PriceDescriptorEnum ForecastBuyDescriptor { get; set; } = PriceDescriptorEnum.unknown;
        public PriceDescriptorEnum ForecastSellDescriptor { get; set; } = PriceDescriptorEnum.unknown;
        public AdvancedPrice? AdvancedSellPrice { get; set; } = null;
        public AdvancedPrice? AdvancedBuyPrice { get; set; } = null;

        [JsonIgnore]
        public bool HasAllActualPrices { get { return (ActualBuyPrice is not null && ActualSellPrice is not null); } }

        [JsonIgnore]
        public bool HasAllForecastPrices { get { return (ForecastBuyPrice is not null && ForecastSellPrice is not null); } }

    }
}