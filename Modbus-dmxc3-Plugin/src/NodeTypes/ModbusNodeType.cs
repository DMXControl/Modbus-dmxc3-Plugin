using LumosLIB.Kernel.Log;
using org.dmxc.lumos.Kernel.Input.v2;
using org.dmxc.lumos.Kernel.Input.v2.PluginNodes;

namespace org.dmxc.lumos.Kernel.Modbus.NodeTypes
{
    /// <summary>
    /// The node type of a data type. Its elements are the addresses of the Modbus server, where a value of the data type can start.
    /// The output shows the value, which a client has written, the input writes the value for the clients.
    /// </summary>
    public sealed class ModbusNodeType : IDisposable
    {
        public const string CATEGORY = "Modbus";
        public const string VALUE_PORT_ID = "Value";
        public const string SET_PORT_ID = "Set";

        /// <summary>
        /// The server keeps 65535 coils and registers, the one with the address A at the index A + 1
        /// </summary>
        private const int SERVER_ARRAY_LENGTH = 65535;

        private static readonly ILumosLog log = LumosLogger.getInstance(typeof(ModbusNodeType));

        private readonly IPluginNodeType _type;
        private readonly object _addressesSync = new object();
        private volatile IReadOnlyList<ushort> _addresses = Array.Empty<ushort>();

        /// <param name="pluginID">The GUID of the Modbus support, which offers all its node types</param>
        public ModbusNodeType(string pluginID, ModbusDataType dataType)
        {
            DataType = dataType;
            _type = InputManager.getInstance().RegisterPluginNodeType(CreateBuilder(pluginID, dataType));
            _type.InputChanged += Type_InputChanged;
            if (DataType.IsCoil)
                ModbusManager.CoilsChanged += ModbusManager_ValuesChanged;
            else
                ModbusManager.HoldingRegistersChanged += ModbusManager_ValuesChanged;
        }

        public ModbusDataType DataType { get; }

        public void Dispose()
        {
            if (DataType.IsCoil)
                ModbusManager.CoilsChanged -= ModbusManager_ValuesChanged;
            else
                ModbusManager.HoldingRegistersChanged -= ModbusManager_ValuesChanged;
            _type.InputChanged -= Type_InputChanged;
            _type.Dispose();
        }

        /// <summary>
        /// Offers the addresses from the first one on, where a value of the data type can start and fits into the server.
        /// The outputs of the new addresses get the current values.
        /// </summary>
        public void SetAddresses(ushort firstAddress, ushort numberOfAddresses)
        {
            lock (_addressesSync)
            {
                var addresses = Enumerable.Range(firstAddress, numberOfAddresses)
                    .Where(address => (address % DataType.Size == 0) && (address + DataType.Size < SERVER_ARRAY_LENGTH))
                    .Select(address => (ushort)address)
                    .ToList();
                var addedAddresses = addresses.Except(_addresses).ToList();
                _addresses = addresses;
                _type.SetElements(addresses.Select(address => new PluginNodeElement(GetElementID(address), $"Address {address}")).ToList());
                addedAddresses.ForEach(SetOutputValue);
            }
        }

        private static string GetElementID(ushort address) => address.ToString();

        private void SetOutputValue(ushort address)
        {
            try
            {
                _type.SetOutputValue(GetElementID(address), VALUE_PORT_ID, DataType.Read(address));
            }
            catch (Exception ex)
            {
                log.ErrorOrDebug(ex);
            }
        }

        /// <param name="firstAddress">The address of the first coil or register, which a client has written</param>
        private void ModbusManager_ValuesChanged(int firstAddress, int numberOfValues)
        {
            foreach (var address in _addresses.Where(address => (address < firstAddress + numberOfValues) && (address + DataType.Size > firstAddress)))
                SetOutputValue(address);
        }

        private void Type_InputChanged(object? sender, PluginNodeInputEventArgs args)
        {
            if ((args.PortID != SET_PORT_ID) || !ushort.TryParse(args.ElementID, out var address))
                return;

            try
            {
                DataType.TryWrite(address, args.Value);
            }
            catch (Exception ex)
            {
                log.ErrorOrDebug(ex);
            }
        }

        private static PluginNodeTypeBuilder CreateBuilder(string pluginID, ModbusDataType dataType)
        {
            return PluginNodeTypeBuilder.Create(pluginID, dataType.Name, $"Modbus {dataType.Name}")
                .WithCategory(CATEGORY)
                .WithDescription($"A value of the type {dataType.Name} in the Modbus server, which clients can read and write")
                .AddOutput(VALUE_PORT_ID, "Value", dataType.IoType, dataType.Min, dataType.Max)
                .AddInput(SET_PORT_ID, "Set", dataType.IoType, dataType.Min, dataType.Max);
        }
    }
}
