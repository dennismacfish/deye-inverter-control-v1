using System;
using System.Collections.Generic;
using System.Text;
using TaranisInterfaces;
using TaranisInterfaces.InverterReadings;


namespace TaranisInterfaces.InverterReadings
{
    
    public record class InverterEnergyReading 
    {
        private double? _dayProduction = 0.0;
        
        public double DayProduction
        {
            get
            {
                if (_dayProduction is null)
                    throw new Exception("InverterEnergy.DayProduction red while null");
                return (double)_dayProduction;
            }
            set
            {
                _dayProduction = value;
            }
        }

        private double? _dayImport = 0.0;
        
        public double DayImport
        {
            get
            {
                if (_dayImport is null)
                    throw new Exception("InverterEnergy.DayImport red while null");
                return (double)_dayImport;
            }
            set
            {
                _dayImport = value;
            }
        }

        private double? _dayExport = 0.0;
        
        public double DayExport
        {
            get
            {
                if (_dayExport is null)
                    throw new Exception("InverterEnergy.DayExport red while null");
                return (double)_dayExport;
            }
            set
            {
                _dayExport = value;
            }
        }

        private double? _dayCharge = 0.0;
        
        public double DayCharge
        {
            get
            {
                if (_dayCharge is null)
                    throw new Exception("InverterEnergy.DayCharge red while null");
                return (double)_dayCharge;
            }
            set
            {
                _dayCharge = value;
            }
        }

        private double? _dayDischarge = 0.0;
        
        public double DayDischarge
        {
            get
            {
                if (_dayDischarge is null)
                    throw new Exception("InverterEnergy.DayDischarge red while null");
                return (double)_dayDischarge;
            }
            set
            {
                _dayDischarge = value;
            }
        }

        private double? _dayConsumption = 0.0;
        
        public double DayConsumption
        {
            get
            {
                if (_dayConsumption is null)
                    throw new Exception("InverterEnergy.DayConsumption red while null");
                return (double)_dayConsumption;
            }
            set
            {
                _dayConsumption = value;
            }
        }

        private ushort? _invBatV = 0;
        
        public ushort InvBatV
        {
            get
            {
                if (_invBatV is null)
                    throw new Exception("InverterEnergy.InvBatV red while null");
                return (ushort)_invBatV;
            }
            set
            {
                _invBatV = value;
            }
        }

        private short? _batA = 0;
        
        public short BatA
        {
            get
            {
                if (_batA is null)
                    throw new Exception("InverterEnergy.BatA red while null");
                return (short)_batA;
            }
            set
            {
                _batA = value;
            }
        }

        private ushort? _invSOC = 0;
        
        public ushort InvSOC 
        { 
            get
            {
                if (_invSOC is null)
                    throw new Exception("InverterEnergy.InvSOC red while null");
                return (ushort)_invSOC;
            }
            set
            {
                _invSOC = value;
            }
        }

        public InverterEnergyReading()
        {

        }
    }
}
