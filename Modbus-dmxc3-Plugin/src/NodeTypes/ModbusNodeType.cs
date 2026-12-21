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

        private readonly IPluginNodeType _type;

        /// <param name="pluginID">The GUID of the Modbus support, which offers all its node types</param>
        public ModbusNodeType(string pluginID, ModbusDataType dataType)
        {
            DataType = dataType;
            _type = InputManager.getInstance().RegisterPluginNodeType(CreateBuilder(pluginID, dataType));
        }

        public ModbusDataType DataType { get; }

        public void Dispose()
        {
            _type.Dispose();
        }

        /// <summary>
        /// Offers the addresses from the first one on, where a value of the data type can start and fits into the server
        /// </summary>
        public void SetAddresses(ushort firstAddress, ushort numberOfAddresses)
        {
            var addresses = Enumerable.Range(firstAddress, numberOfAddresses)
                .Where(address => (address % DataType.Size == 0) && (address + DataType.Size < SERVER_ARRAY_LENGTH));
            _type.SetElements(addresses.Select(address => new PluginNodeElement(address.ToString(), $"Address {address}")).ToList());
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
