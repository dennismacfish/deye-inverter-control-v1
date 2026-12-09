using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;

namespace InverterAccessService.ModbusUtilities
{
    public struct BitStruct16
    {
        private ushort value; 
        public BitStruct16(ushort value) { this.value = value; }

        public bool Bit0 { get { return (value & 0x1) != 0; } }
        public bool Bit1 { get { return (value & 0x2) != 0; } }
        public bool Bit2 { get { return (value & 0x4) != 0; } }
        public bool Bit3 { get { return (value & 0x8) != 0; } }
        public bool Bit4 { get { return (value & 0x10) != 0; } }
        public bool Bit5 { get { return (value & 0x20) != 0; } }
        public bool Bit6 { get { return (value & 0x40) != 0; } }
        public bool Bit7 { get { return (value & 0x80) != 0; } }
        public bool Bit8 { get { return (value & 0x100) != 0; } }
        public bool Bit9 { get { return (value & 0x20) != 0; } }
        public bool Bit10 { get { return (value & 0x40) != 0; } }
        public bool Bit11 { get { return (value & 0x80) != 0; } }
        public bool Bit12 { get { return (value & 0x100) != 0; } }
        public bool Bit13 { get { return (value & 0x200) != 0; } }
        public bool Bit14{ get { return (value & 0x400) != 0; } }
        public bool Bit15 { get { return (value & 0x800) != 0; } }
    }

    public static class ModbusRegisterHelpers
    {
        // Helper: interpret a single Modbus register as signed 16-bit
        public static short ToInt16(ushort value) => unchecked((short)value);

        public static ushort FromFloat(float value, bool isSigned)
        {
            short v1 = unchecked((short)value);
            ushort v2 = unchecked((ushort)v1);
            return v2;
        }

        // Helper: interpret two registers as signed 32-bit integer.
        // By default assumes Modbus word order: reg0 = high word, reg1 = low word.
        // If swapWords is true, reg0/1 are swapped (reg0 = low, reg1 = high).
        public static int ToInt32(ushort reg0, ushort reg1, bool swapWords = false)
        {
            if (swapWords)
            {
                var t = reg0; reg0 = reg1; reg1 = t;
            }
            uint combined = ((uint)reg0 << 16) | reg1;
            return unchecked((int)combined);
        }

        public static BitStruct16 ToBitStruct16(ushort reg)
        {;
            return new BitStruct16(reg);
        }

        // Helper: interpret two registers as IEEE 754 float (32-bit).
        // Assumes registers are big-endian per Modbus (reg0 = high word).
        // Set swapWords=true if device uses swapped word order.
        public static float ToFloat(ushort reg0, ushort reg1, bool swapWords = false)
        {
            if (swapWords)
            {
                var t = reg0; reg0 = reg1; reg1 = t;
            }

            var bytes = new byte[4];
            // write in big-endian (Modbus register order)
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(0, 2), reg0);
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(2, 2), reg1);

            // BitConverter expects system endianness; convert if necessary
            if (BitConverter.IsLittleEndian)
                Array.Reverse(bytes);

            return BitConverter.ToSingle(bytes, 0);
        }
    }
}
