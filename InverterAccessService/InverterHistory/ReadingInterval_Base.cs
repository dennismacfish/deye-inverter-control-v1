using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;

namespace InverterAccessService.InverterHistory
{
    public abstract record class ReadingInterval_Base<TInterval> where TInterval : ReadingInterval_Base<TInterval>
    {
        internal ReadingIntervals_Base<TInterval>? container;
        public int index;

        protected ReadingInterval_Base(ReadingIntervals_Base<TInterval> container, int index)
        {
            this.container = container;
            this.index = index;
        }

        protected ReadingInterval_Base(int index)
        {
            container = null;
            this.index = index;
        }

        public virtual TInterval CreateCopy()
        {
            var copy = (TInterval)this.MemberwiseClone();
            return copy;
        }

        public DateTime StartTime 
        { 
            get 
            { 
                return container!.StartTime.DateTime.AddSeconds(index * container.IntervalType.ToSeconds()); 
            } 
        }

        public DateTime EndTime
        {
            get
            {
                return container!.StartTime.DateTime.AddSeconds((index+1) * container.IntervalType.ToSeconds());
            }
        }
    }
}
