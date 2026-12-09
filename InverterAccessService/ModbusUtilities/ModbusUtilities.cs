using System.Buffers.Binary;
using System.Net.Sockets;
using InverterAccessService.Utilities;


using TaranisInterfaces;


namespace InverterAccessService.ModbusUtilities
{
    public class ModbusRegisterAttributes 
    {
        private ushort address;
        private ushort? secondWordAddress;
        private ModbusRegisterType registerType;
        private InverterAttributeType attributeType;
        private double? factor;
        private double? offset;
        private bool highOrderFirst = false; // default to low-order first (little-endian)
        private bool canRead = true;
        private bool canWrite = false;

        public ModbusRegisterAttributes(ushort address, ModbusRegisterType registerType, InverterAttributeType attributeType, double? factor = null, 
            double? offset = null, bool highOrderFirst = false, ushort? secondWordAddress = null, bool canRead = true, bool canWrite = false)
        {
            this.address = address;
            this.registerType = registerType;
            this.attributeType = attributeType;
            this.factor = factor;
            this.offset = offset;
            this.highOrderFirst = highOrderFirst;
            this.canRead = canRead;
            this.canWrite = canWrite;
            if (registerType.ToWordCount() == 2)
            {
                if (secondWordAddress == null)
                {
                    this.secondWordAddress = (ushort)(address + 1);
                }
                else
                {
                    this.secondWordAddress = secondWordAddress;
                }
            }
        }

        public ushort Address() { return address; }
        public ushort SecondWordAddress()
        {
            if (secondWordAddress == null)
            {
                throw new InvalidOperationException($"Register {FullName} at address {address} is not a double-word register and does not have a second word address.");
            }
            else
                return (ushort)secondWordAddress;
        }
        public ushort WordCount() { return registerType.ToWordCount(); }
        public ModbusRegisterType RegisterType() { return registerType; }
        public bool IsSigned() { return registerType.IsSigned(); }
        public string FullName { get { return InverterAttributes.GetAttributeByAttributeType(attributeType).FullName; } }
        public string ShortName { get { return InverterAttributes.GetAttributeByAttributeType(attributeType).ShortName; } }
        public double? Factor() { return factor; }
        public EnergyUnit Unit() { return InverterAttributes.GetAttributeByAttributeType(attributeType).Unit; }
        public double? Offset() { return offset; }
        public bool HighOrderFirst() { return highOrderFirst; }
        public bool SwapWords() { return !highOrderFirst; }
        public bool CanRead { get { return canRead; } }
        public bool CanWrite { get { return canWrite; }} 
        public InverterAttributeType AttributeType { get { return attributeType; } }
    }

    public class RegisterAttributesAndValues 
    {
        public ushort Address { get; private set; }
        public bool IsSecondWordPlaceHolder { get; private set; } = false;
        public ModbusRegisterAttributes ModbusRegister { get; private set; }
        public bool ValueLoaded { get; private set; }

        private ushort _currentValue = 0;
        public ushort CurrentValue 
        { 
            get { return _currentValue; } 
            set
            {
                _currentValue = value;
                ValueLoaded = true;
            }
        } 

        public RegisterAttributesAndValues(ushort address, ModbusRegisterAttributes modbusRegister, bool isSecondWordPlaceHolder = false)
        {
            Address = address;
            this.ModbusRegister = modbusRegister;
            this.IsSecondWordPlaceHolder = isSecondWordPlaceHolder;
        }

        public static double? GetRegisterValue(RegisterAttributesAndValues register, RegisterRangeForGroupId registerRange)
        {
            double value;
            ModbusRegisterAttributes inverterRegister = register.ModbusRegister;

            try
            {
                if (inverterRegister.WordCount() == 2)
                {
                    ushort reg0 = register.CurrentValue;
                    ushort secondIndex = (ushort)registerRange.RegisterList.FindIndex(f => f.Address.Equals(inverterRegister.SecondWordAddress));
                    RegisterAttributesAndValues? requested = registerRange.RegisterList[secondIndex];
                    ushort reg1;
                    if (requested is null)
                    {
                        Console.WriteLine($"  [{inverterRegister.Address()}] {inverterRegister.FullName} = ERROR: Second word register not found at index {secondIndex}");
                        return null;
                    }
                    else
                        reg1 = requested.CurrentValue;

                    if (inverterRegister.SwapWords())
                    {
                        var t = reg0; reg0 = reg1; reg1 = t;
                    }
                    value = (inverterRegister.IsSigned() ? ModbusRegisterHelpers.ToInt32(reg0, reg1) : ((long)reg0 << 16 | reg1));
                }
                else
                {
                    value = (inverterRegister.IsSigned() ? ModbusRegisterHelpers.ToInt16(register.CurrentValue) : register.CurrentValue);
                }
                double? temp = inverterRegister.Factor();
                if (temp is not null)
                    value *= (double)temp;
                temp = inverterRegister.Offset();
                if (temp is not null)
                    value += (double)temp;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [{inverterRegister.Address()}] {inverterRegister.FullName} = ERROR: {ex.Message}");
                return null;
            }
            return value;
        }
    }
}
