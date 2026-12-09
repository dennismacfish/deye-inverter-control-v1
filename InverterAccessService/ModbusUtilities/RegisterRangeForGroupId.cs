using System;
using System.Collections.Generic;
using System.Text;
using EnergyUtilities;
using TaranisInterfaces;
using InverterAccessService.Utilities;

namespace InverterAccessService.ModbusUtilities
{
    public class RegisterRangeForGroupId 
    {
        public AttributeGroupId GroupId { get; private set; }

        private List<RegisterAttributesAndValues> registerList = new List<RegisterAttributesAndValues>();

        public RegisterRangeForGroupId(ModbusRegisterAttributes[] inverterRegisters, AttributeGroupId groupId)
        {
            GroupId = groupId;
            LoadRegisterRequestList(groupId, inverterRegisters);
        }

        public List<RegisterAttributesAndValues> RegisterList { get { return registerList; } }

        private void LoadRegisterRequestList(AttributeGroupId groupId, ModbusRegisterAttributes[] inverterRegisters)
        {
            AttributeGroup group = InverterAttributes.AttributeGroups.First(g => g.Id == groupId);

            // Scan all known register types
            ushort nextIndex = 0;
            while (nextIndex < inverterRegisters.Length)
            {
                ModbusRegisterAttributes register = inverterRegisters[nextIndex];
                // Select only thise in the requested group
                if (group.AttributeTypes.Contains(register.AttributeType) == false)
                {
                    nextIndex++;
                    continue;
                }

                try
                {
                    AddRequest(register.Address(), inverterRegisters[nextIndex]);
                    nextIndex++;
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Error loading register at address {inverterRegisters[nextIndex].Address()}: {ex.Message}", ex);
                }
            }
        }

        private void AddRequest(ushort address, ModbusRegisterAttributes modbusRegister, bool isSecondWord = false)
        {
            int i = 0;
            while (i < registerList.Count)
            {
                if (registerList[i].Address > address)
                    break;
                i++;
            }
            RegisterAttributesAndValues request = new RegisterAttributesAndValues(address, modbusRegister, isSecondWord);
            if (i < registerList.Count)
            {

                registerList.Insert(i, request);
            }
            else
            {
                registerList.Add(request);
            }

            if (isSecondWord)
                return;

            if (modbusRegister.WordCount() == 2)
            {
                ushort secondWordAddress = modbusRegister.SecondWordAddress();
                AddRequest(secondWordAddress, modbusRegister, true);
            }
        }

        public List<RegisterAttributesAndValues>? FindNextContiguousRegisterRange(ref ushort nextIndex)
        {
            if (nextIndex >= registerList.Count)
                return null;
            
            List<RegisterAttributesAndValues> requestedRegisters = new List<RegisterAttributesAndValues>();

            while (nextIndex < registerList.Count)
            {
                ushort lastAddress= registerList[nextIndex].Address;
                var item = registerList[nextIndex++];                
                requestedRegisters.Add(item);
                if (nextIndex < registerList.Count && registerList[nextIndex].Address != lastAddress + 1)
                    break;
            }
            return requestedRegisters;
        }
    }

    public class RegisterRangePut : RegisterRangeForGroupId
    {
        public RegisterRangePut(ModbusRegisterAttributes[] inverterRegisters, AttributeGroupId groupId) : base(inverterRegisters, groupId)
        {

        }

    }
}
