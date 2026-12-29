using LumosLIB.Kernel.Log;
using org.dmxc.lumos.Kernel.Input.v2;
using org.dmxc.lumos.Kernel.Input.v2.Nodes;
using org.dmxc.lumos.Kernel.Input.v2.PluginNodes;
using T = LumosLIB.Tools.I18n.DummyT;

namespace org.dmxc.lumos.Kernel.Modbus.NodeTypes
{
    /// <summary>
    /// The node type of a data type. The user types the address of the Modbus server at the node, where a value of the data type starts.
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

        /// <param name="pluginID">The GUID of the Modbus support, which offers all its node types</param>
        public ModbusNodeType(string pluginID, ModbusDataType dataType)
        {
            DataType = dataType;
            _type = InputManager.getInstance().RegisterPluginNodeType(CreateBuilder(pluginID, dataType));
            _type.InputChanged += Type_InputChanged;
            _type.UsedElementsChanged += Type_UsedElementsChanged;
            if (DataType.IsCoil)
                ModbusManager.CoilsChanged += ModbusManager_ValuesChanged;
            else
                ModbusManager.HoldingRegistersChanged += ModbusManager_ValuesChanged;

            // Nodes of a loaded project may use addresses already
            SetOutputValues(_type.UsedElements);
        }

        public ModbusDataType DataType { get; }

        public void Dispose()
        {
            if (DataType.IsCoil)
                ModbusManager.CoilsChanged -= ModbusManager_ValuesChanged;
            else
                ModbusManager.HoldingRegistersChanged -= ModbusManager_ValuesChanged;
            _type.UsedElementsChanged -= Type_UsedElementsChanged;
            _type.InputChanged -= Type_InputChanged;
            _type.Dispose();
        }

        /// <summary>
        /// The largest address, where a value of the data type starts and still fits into the server
        /// </summary>
        public static long GetMaxAddress(ModbusDataType dataType) => (SERVER_ARRAY_LENGTH - 1 - dataType.Size) / dataType.Size * dataType.Size;

        /// <summary>
        /// Sends the current values of the addresses, which nodes use
        /// </summary>
        private void SetOutputValues(IEnumerable<string> elementIDs)
        {
            foreach (var elementID in elementIDs)
            {
                if (!ushort.TryParse(elementID, out var address))
                    continue;

                try
                {
                    _type.SetOutputValue(elementID, VALUE_PORT_ID, DataType.Read(address));
                }
                catch (Exception ex)
                {
                    log.ErrorOrDebug(ex);
                }
            }
        }

        private void Type_UsedElementsChanged(object? sender, PluginNodeUsedElementsEventArgs args) => SetOutputValues(args.AddedElementIDs);

        /// <param name="firstAddress">The address of the first coil or register, which a client has written</param>
        private void ModbusManager_ValuesChanged(int firstAddress, int numberOfValues)
        {
            var changedElementIDs = _type.UsedElements.Where(elementID =>
                ushort.TryParse(elementID, out var address) && (address < firstAddress + numberOfValues) && (address + DataType.Size > firstAddress));
            SetOutputValues(changedElementIDs.ToList());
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

        /// <summary>
        /// The input sources and output sinks of older projects become nodes of this type with the address at the end of their IDs
        /// </summary>
        private static NodeTypeBuilder CreateBuilder(string pluginID, ModbusDataType dataType)
        {
            var legacyTypeName = dataType.Name.ToLowerInvariant();
            return NodeTypeBuilder.Create(pluginID, dataType.Name, $"Modbus {dataType.Name}")
                .WithCategory(CATEGORY)
                .WithDescription($"A value of the type {dataType.Name} in the Modbus server, which clients can read and write")
                .WithElementInput(T._("Address"), 0, GetMaxAddress(dataType), dataType.Size)
                .AddOutput(VALUE_PORT_ID, "Value", dataType.IoType, dataType.Min, dataType.Max)
                .AddInput(SET_PORT_ID, "Set", dataType.IoType, dataType.Min, dataType.Max)
                .AddLegacyMappingPrefix($"{legacyTypeName}ModbusRegisterSource-", false, VALUE_PORT_ID)
                .AddLegacyMappingPrefix($"{legacyTypeName}ModbusRegisterSink-", true, SET_PORT_ID);
        }
    }
}
