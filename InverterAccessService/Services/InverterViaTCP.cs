using EnergyUtilities;
using ModbusUtilities;
using NModbus;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using TaranisInterfaces;

namespace InverterAccessService.Services
{
    public class InverterViaTCP(ILogger<InverterViaTCP> logger) : BackgroundService
    {
        private IModbusMaster? master = null;
        private TcpClient? tcpClient = null;
        private string inverterModbusIP = "192.168.10.165";
        private int inverterModbusPort = 502;

        private readonly SemaphoreSlim _tcpLock = new(1, 1);
        private int _nextRequestId;

        //private readonly ConcurrentDictionary<int, TaskCompletionSource<string>> _pendingRequests = new();
        private CancellationToken _stoppingToken;
        private bool restartRequired = false;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("InverterViaTCP - Starting");
            while (!stoppingToken.IsCancellationRequested)
            {
                Exception? exception = null;
                try
                {
                    await StartProcessingAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // Expected when the service is stopped via Ctrl+C; exit gracefully.
                }
                catch (Exception e)
                {
                    logger.LogError(e, "InverterViaTCP - Threw Unhandled Exception");
                    exception = e;
                }
                finally
                {
                    if (exception is not null && !stoppingToken.IsCancellationRequested)
                    {
                        logger.LogInformation("InverterViaTCP - Retry after exception in 10 seconds");
                        await Task.Delay(10000, stoppingToken);
                    }
                }
            }
            logger.LogInformation("InverterViaTCP - Stopping");
        }

        public async Task StartProcessingAsync(CancellationToken stoppingToken)
        {
            _stoppingToken = stoppingToken;
            while (!stoppingToken.IsCancellationRequested)
            {
                // Just sit here allowing async requests to be processed
                await Task.Delay(1000, stoppingToken);
                bool haveLock = await _tcpLock.WaitAsync(20000, stoppingToken);
                if (!haveLock && !stoppingToken.IsCancellationRequested)
                    logger.LogInformation("InverterViaTCP.StartProcessingAsync - Failed to acquire Lock");
                try
                {
                    if (restartRequired)
                    {
                        CloseConnection();
                        restartRequired = false;
                    }
                }
                catch(Exception e)
                {
                    logger.LogError(e, "InverterViaTCP.StartProcessingAsync");
                }
                finally
                {
                    if (haveLock)
                        _tcpLock.Release();
                }
            }
        }

        public async Task<RegisterRangeForGroupId?[]?> ReadModbusAsync(
            AttributeGroupId[] attributeGroups
        )
        {
            bool haveLock = false;
            RegisterRangeForGroupId[]? registerRanges = null;
            try
            {
                // Safely lock the connection for communication
                haveLock = await _tcpLock.WaitAsync(20000, _stoppingToken);
                if (!haveLock)
                {
                    logger.LogTrace("InverterViaTCP.ReadModbusAsync - Failed to acquire tcp lock");
                    return null;
                }
                registerRanges = new RegisterRangeForGroupId[
                    attributeGroups.Length
                ];

                if (await EstablishInverterConnectionAsync())
                    for (int i = 0; i < attributeGroups.Length; i++)
                    {
                        var value = LoadRequestedValues(
                            master,
                            Settings.DeyeModbus.DeyeRegisters,
                            attributeGroups[i],
                            _stoppingToken
                        );
                        if (value is not null)
                            registerRanges[i] = value;
                        else
                        {
                            restartRequired = true;
                            CloseConnection();
                            return null;
                        }
                    }
            }
            catch (OperationCanceledException)
            {

            }
            catch (Exception ex)
            {
                logger.LogError("InverterViaTCP.ReadModbusAsync - Threw Exception: {ex}", ex);
                restartRequired = true;
                registerRanges = null;
            }
            finally
            {
                CloseConnection();
                if (haveLock)
                    _tcpLock.Release();
            }
            return registerRanges;
        }

        public async Task WriteRegisterRangeValuesAsync(RegisterRangeForGroupId[] registerRanges)
        {
            ushort nextIndex = 0;

            List<RegisterAttributesAndValues>? nextRange;
            bool haveLock = false;
            
            try
            {
                // Safely lock the connection for communication
                haveLock = await _tcpLock.WaitAsync(20000, _stoppingToken);
                if (!haveLock)
                {
                    logger.LogTrace("InverterViaTCP.WriteRegisterRangeValuesAsync - Failed to acquire tcp lock");
                    return;
                }
                if (await EstablishInverterConnectionAsync())
                    foreach (var registerRange in registerRanges)
                    {
                        while (( nextRange = registerRange.FindNextContiguousRegisterRange(ref nextIndex))
                                is not null)
                        {
                            try
                            {
                                ushort[] data = new ushort[nextRange.Count];
                                for (int j = 0; j < nextRange.Count; j++)
                                    data[j] = nextRange[j].CurrentValue;
                                WriteRegisters(nextRange[0].Address, data);
                            }
                            catch (OperationCanceledException)
                            {
                                // cancellation requested
                                break;
                            }
                            catch (Exception ex)
                            {
                                logger.LogError(ex, "InverterViaTCP.WriteRegisterRangeValues Read error, will reconnect");
                                return;
                            }
                        }
                    }
            }
            catch(OperationCanceledException)
            {
            }
            catch(Exception ex)
            {
                logger.LogError("InverterViaTCP.WriteRegisterRangeValuesAsync - Threw Exception: {ex}", ex);
                restartRequired = true;
            }
            finally
            {
                CloseConnection();
                if (haveLock)
                    _tcpLock.Release();
            }
        }


        public async Task WriteModbusRegistersAsync(
            InverterAttributeType attributeType,
            int addressOffset,
            ushort[] values
        )
        {
            bool haveLock = false;
            
            try
            {
                // Safely lock the connection for communication
                haveLock = await _tcpLock.WaitAsync(20000, _stoppingToken);
                if (!haveLock)
                {
                    logger.LogTrace("InverterViaTCP.WriteModbusRegistersAsync - Failed to acquire tcp lock");
                    return;
                }
                if (await EstablishInverterConnectionAsync())
                {
                    ModbusRegisterAttributes registerAttributes = Settings.DeyeModbus.GetModbusRegisterFromAttributeType(attributeType);
                    WriteRegisters((ushort)(registerAttributes.Address() + addressOffset), values);
                }
            }
            catch(OperationCanceledException)
            {
            }
            catch(Exception ex)
            {
                logger.LogError("InverterViaTCP.WriteModbusRangeValuesAsync - Threw Exception: {ex}", ex);
                restartRequired = true;
            }
            finally
            {
                CloseConnection();
                if (haveLock)
                    _tcpLock.Release();
            }
        }

        private void WriteRegisters(ushort startAddress, ushort[] values)
        {
            var registers = ReadHoldingRegisters(master!, 1, startAddress, (ushort)values.Length, _stoppingToken);
            if (_stoppingToken.IsCancellationRequested)
                return; 
            WriteOnlyChangedRegisters(startAddress, registers, values);
        }

        private void WriteOnlyChangedRegisters(ushort startAddress, ushort[] curValues, ushort[] newValues)
        {
            ushort? changedAddress = null;

            for(int i = 0; i < curValues.Length; i++)
            {
                if (curValues[i] != newValues[i])
                {
                    if (changedAddress == null)
                        changedAddress = (ushort)(startAddress + i);
                }
                else if (changedAddress != null)
                {
                    // Write the changed range
                    ushort length = (ushort)((startAddress + i) - changedAddress.Value);
                    ushort[] changedValues = new ushort[length];
                    Array.Copy(newValues, changedAddress.Value - startAddress, changedValues, 0, length);
                    master!.WriteMultipleRegisters(1, changedAddress.Value, changedValues);
                    changedAddress = null;
                }
            }
            if (changedAddress != null)
            {
                // Write the changed range
                ushort endAddress = (ushort)(startAddress + curValues.Length - 1);
                ushort length = (ushort)(endAddress - changedAddress.Value + 1);
                ushort[] changedValues = new ushort[length];
                Array.Copy(newValues, changedAddress.Value - startAddress, changedValues, 0, length);
                master!.WriteMultipleRegisters(1, changedAddress.Value, changedValues);
            }
        }

        private async Task<bool> EstablishInverterConnectionAsync()
        {
            bool res = true;
            if (master == null)
            {
                try
                {
                    (master, tcpClient) = await OpenTCPConnection(
                        inverterModbusIP,
                        inverterModbusPort,
                        _stoppingToken
                    );
                    logger.LogTrace("InverterViaTCP.EstablishInverterConnectionAsync Connected. Entering async read loop. Press Ctrl+C to exit.");
                }
                catch (Exception ex)
                {
                    restartRequired = true;
                    res = false;
                    try
                    {
                        CloseConnection();
                    }
                    catch (Exception ex2)
                    {
                        res = false;
                        logger.LogError(ex2, "InverterViaTCP.EstablishInverterConnectionAsync - Connection close failed");
                    }
                    logger.LogError(ex, "InverterViaTCP.EstablishInverterConnectionAsync - Failed to connect");
                }
            }
            return res;
        }

        // If the connection is not closed and the network connection fails;
        // WiFi issue or computer sleep; the Elfin device at the inverter may not respond to the next read request, causing an exception.
        // The Elfin holds the connection for quite a while and can eventually refuse reconnection requests once it has 3 old connections
        private void CloseConnection()
        {
            if (master != null)
            {
                try
                {
                    master.Dispose();
                }
                catch { }
                master = null;
            }
            if (tcpClient != null)
            {
                try
                {
                    tcpClient.Close();
                }
                catch { }
                try
                {
                    tcpClient.Dispose();
                }
                catch { }
                tcpClient = null;
            }
        }

        public async Task<(IModbusMaster, TcpClient)> OpenTCPConnection(
            string ip,
            int port,
            CancellationToken ct
        )
        {
            logger.LogTrace("InverterViaTCP.OpenTCPConnection Connecting to {ip}:{port}...", ip, port);
            
            TcpClient? tcp = new TcpClient();
            var connectTask = tcp.ConnectAsync(ip, port);
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                var completed = await Task.WhenAny(connectTask, Task.Delay(-1, linked.Token));
                if (completed != connectTask)
                {
                    // Cancelled
                    throw new OperationCanceledException();
                }
                await connectTask; // ensure exceptions propagate
            }
            var factory = new ModbusFactory();
            IModbusMaster master = factory.CreateMaster(tcp);
            return (master, tcp);
        }

        public static async Task<byte[]> ReadExactAsync(
            NetworkStream stream,
            int count,
            CancellationToken ct
        )
        {
            var buffer = new byte[count];
            var offset = 0;
            while (offset < count)
            {
                var read = await stream
                    .ReadAsync(buffer, offset, count - offset, ct)
                    .ConfigureAwait(false);
                if (read == 0)
                    throw new InvalidOperationException("Remote socket closed");
                offset += read;
            }
            return buffer;
        }

        public static ushort[] ReadHoldingRegisters(
            IModbusMaster master,
            byte unitId,
            ushort startAddress,
            ushort numRegisters,
            CancellationToken ct
        )
        {
            ushort[] registers = master.ReadHoldingRegisters(unitId, startAddress, numRegisters);

            return registers;
        }

        

        /*
        public async Task<(
            ushort[] Registers,
            ushort TransactionId
        )> WriteHoldingRegistersAsync(
            NetworkStream stream,
            ushort transactionId,
            byte unitId,
            ushort startAddress,
            ushort numRegisters,
            CancellationToken ct
        )
        {
            // Build MBAP + PDU
            // MBAP: Transaction ID (2) | Protocol ID (2 = 0) | Length (2) | Unit ID (1)
            // PDU: Function (1=3) | Start Addr (2) | Quantity (2)
            transactionId++;
            if (transactionId == 0)
                transactionId = 1;

            var request = new byte[12];
            // Transaction ID
            BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(0, 2), transactionId);
            // Protocol ID = 0
            BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(2, 2), 0);
            // Length = UnitID(1) + PDU(1+2+2) = 6
            BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(4, 2), 6);
            // Unit ID
            request[6] = unitId;
            // Function code 3
            request[7] = 3;
            // Start address
            BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(8, 2), startAddress);
            // Quantity
            BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(10, 2), numRegisters);

            // Send
            //await stream.WriteAsync(request, 0, request.Length, ct).ConfigureAwait(false);
            try
            {
                stream.Write(request, 0, request.Length);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "InverterViaTCP.WriteHoldingRegistersAsync");
            }

            // Read MBAP header (7 bytes)
            var header = await ReadExactAsync(stream, 7, ct).ConfigureAwait(false);

            var respTransactionId = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(0, 2));
            var protocolId = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(2, 2));
            var length = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(4, 2));
            var respUnitId = header[6];

            if (protocolId != 0)
                throw new InvalidOperationException("Invalid protocol id in response.");

            // length includes unit id + pdu. We've already read unit id as part of header.
            var pduLength = length - 1;
            var pdu = await ReadExactAsync(stream, pduLength, ct).ConfigureAwait(false);

            var functionCode = pdu[0];
            if (functionCode == (3 + 0x80))
            {
                var exceptionCode = pdu[1];
                throw new InvalidOperationException($"Modbus exception code: {exceptionCode}");
            }
            if (functionCode != 3)
                throw new InvalidOperationException($"Unexpected function code: {functionCode}");

            var byteCount = pdu[1];
            if (byteCount != numRegisters * 2)
                throw new InvalidOperationException($"Unexpected byte count: {byteCount}");

            var registers = new ushort[numRegisters];
            for (int i = 0; i < numRegisters; i++)
            {
                registers[i] = BinaryPrimitives.ReadUInt16BigEndian(pdu.AsSpan(2 + i * 2, 2));
            }

            return (registers, transactionId);
        }
        */

        public RegisterRangeForGroupId? RetrieveRequestedValues(
            ModbusRegisterAttributes[] deyeRegisters,
            IModbusMaster master,
            AttributeGroupId groupId,
            CancellationToken ct
        )
        {
            ushort nextIndex = 0;
            RegisterRangeForGroupId registerRange = new RegisterRangeForGroupId(
                deyeRegisters,
                groupId
            );
            List<RegisterAttributesAndValues>? nextRange;

            while (
                (nextRange = registerRange.FindNextContiguousRegisterRange(ref nextIndex))
                    is not null
            )
            {
                try
                {
                    var registers = ReadHoldingRegisters(
                        master,
                        1,
                        nextRange[0].Address,
                        (ushort)nextRange.Count,
                        ct
                    );

                    //ushort deyeIndex = nextRange.Index;
                    int i = 0;
                    while (i < registers.Length)
                    {
                        ModbusRegisterAttributes deyeRegister = nextRange[i].ModbusRegister;
                        ushort value = registers[i];
                        nextRange[i].CurrentValue = value;
                        i++;
                    }
                }
                catch (OperationCanceledException)
                {
                    // cancellation requested
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "InverterViaTCP.RetrieveRequestedValues");
                    return null; // go reconnect
                }
            }
            return registerRange;
        }

        public RegisterRangeForGroupId? LoadRequestedValues(
            IModbusMaster master,
            ModbusRegisterAttributes[] modbusRegisters,
            AttributeGroupId groupId,
            CancellationToken ct
        )
        {
            var registerRange = RetrieveRequestedValues(modbusRegisters, master, groupId, ct);
            return registerRange;
        }
    }
}
