using System;
using System.Collections.Generic;
using System.Text;

namespace InverterAccessService.InverterHistory
{
    public interface IPowerReading
    {
        public float Reading { get; set; }
    }

    public interface IPowerConsolidationReading : IPowerReading
    {
        public float AvgReading { get; set; }
        public float MinReading { get; set; }
        public float MaxReading { get; set; }
    }

    public interface IPVPowerReading
    {
        public ushort Reading { get; set; }
    }

    public interface IPVPowerConsolidationReading : IPVPowerReading
    {
        public ulong AvgReading { get; set; }
        public ushort MinReading { get; set; }
        public ushort MaxReading { get; set; }
    }

    public record struct PVPowerReading : IPVPowerReading
    {
        public ushort reading;

        public ushort Reading { get { return reading; } set { reading = value; } }

        public PVPowerReading CreateCopy()
        {
            return new PVPowerReading() { reading = this.reading };
        }
    }

    public record struct PVPowerConsolidatedReading : IPVPowerConsolidationReading
    {
        public ushort reading;
        public ulong avgReading;
        public ushort minReading;
        public ushort maxReading;

        public ushort Reading { get { return reading; } set { reading = value; } }
        public ulong AvgReading { get { return avgReading; } set { avgReading = value; } }
        public ushort MinReading { get { return minReading; } set { minReading = value; } }
        public ushort MaxReading { get { return maxReading; } set { maxReading = value; } }

        public PVPowerConsolidatedReading()
        {
            minReading = ushort.MaxValue;
            maxReading = ushort.MinValue;
            avgReading = 0;
        }

        public PVPowerConsolidatedReading CreateCopy()
        {
            return new PVPowerConsolidatedReading() 
            { reading = this.reading, avgReading = this.avgReading, minReading = this.minReading, maxReading = this.maxReading };
        }
    }

    public record struct PowerReading : IPowerReading
    {
        public float reading;

        public float Reading { get { return reading; } set { reading = value; } }

        public PowerReading CreateCopy()
        {
            return new PowerReading() { reading = this.reading };
        }   
    }

    public record struct PowerConsolidatedReading : IPowerConsolidationReading
    {
        public float reading;
        public float avgReading;
        public float minReading;
        public float maxReading;

        public float Reading { get { return reading; } set { reading = value; } }
        public float AvgReading { get { return avgReading; } set { avgReading = value; } }
        public float MinReading { get { return minReading; } set { minReading = value; } }
        public float MaxReading { get { return maxReading; } set { maxReading = value; } }

        public PowerConsolidatedReading()
        {
            minReading = float.MaxValue;
            maxReading = float.MinValue;
            avgReading = 0;
        }

        public PowerConsolidatedReading CreateCopy()
        {
            return new PowerConsolidatedReading()
            { reading = this.reading, avgReading = this.avgReading, minReading = this.minReading, maxReading = this.maxReading };
        }

    }
}
