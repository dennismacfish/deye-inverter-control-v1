using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace InverterAccessService.InverterHistory
{
    public record class ReadingInterval_LoadEstimate : ReadingInterval_Base<ReadingInterval_LoadEstimate>
    {
        public double LoadAverage_W { get; set; }
        public double PowerLossAverage_W { get; set; }

        public ReadingInterval_LoadEstimate(ReadingIntervals_LoadEstimate container, int index) : base(container, index)
        {
            LoadAverage_W = 0.0;
            PowerLossAverage_W = 0.0;
        }

        protected ReadingIntervals_LoadEstimate Container { get { return (ReadingIntervals_LoadEstimate)container; } }
    }
}
