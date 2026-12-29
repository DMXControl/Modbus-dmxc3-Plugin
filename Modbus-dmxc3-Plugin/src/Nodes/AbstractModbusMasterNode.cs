using LumosLIB.Kernel;
using LumosLIB.Kernel.Log;
using LumosProtobuf;
using LumosProtobuf.Input;
using org.dmxc.lumos.Kernel.Input.v2;
using org.dmxc.lumos.Kernel.Input.v2.Nodes;
using System.Collections.Concurrent;
using System.Net.NetworkInformation;
using T = LumosLIB.Tools.I18n.DummyT;

namespace org.dmxc.lumos.Kernel.Modbus.Nodes
{
    /// <summary>
    /// Shows the registers of a remote device, each one at an own output
    /// </summary>
    public abstract class AbstractModbusMasterNode : BaseNode
    {
        public const string IP_ADDRESS_ID = "IPAddress";
        public const string PORT_ID = "Port";
        public const string PING_OUTPUT_ID = "TG2OYS50Q2UQ";
        public const string PING_INPUT_ID = "FMJRM0D0UGBY";
        private const string REGISTER_OUTPUT_ID_PREFIX = "KGZU067STMC5";

        private const string LEGACY_PING_NAME = "PING";
        private const int PING_TIMEOUT_MS = 200;

        private static readonly ILumosLog log = LumosLogger.getInstance(typeof(AbstractModbusMasterNode));

        private readonly string _legacyTypeID;
        private readonly AbstractModbusMaster _device;
        private readonly Dictionary<AbstractModbusMaster.AbstractModbusRegister, string> _outputIDs;

        // Only the outputs, whose values are known already
        private readonly ConcurrentDictionary<string, object> _outputValues = new ConcurrentDictionary<string, object>();

        /// <param name="device">The device of this node with its default address</param>
        protected AbstractModbusMasterNode(string typeID, string legacyTypeID, string name, AbstractModbusMaster device)
            : base(typeID, name, KnownCategories.ELECTRICITY)
        {
            _legacyTypeID = legacyTypeID;
            _device = device;
            _outputIDs = device.Registers.ToDictionary(register => register, CreateOutputID);
        }

        /// <summary>
        /// The addresses of the registers, whose outputs a new node shows. All, if it is null.
        /// </summary>
        protected virtual IReadOnlyCollection<ushort>? DefaultVisibleAddresses => null;

        /// <returns>The ID of the output, which shows the register</returns>
        public static string CreateOutputID(AbstractModbusMaster.AbstractModbusRegister register) => $"{REGISTER_OUTPUT_ID_PREFIX}_{register.Address}_{register.Name}";

        protected override void Describe(NodeTypeBuilder builder)
        {
            _ = builder.WithLegacyTypeID(_legacyTypeID)
                       .AddTextSetting(IP_ADDRESS_ID, T._("IP address"), _device.IPAddress)
                       .AddIntegerSetting(PORT_ID, T._("Port"), _device.Port, 1, ushort.MaxValue)
                       .AddButtonInput(PING_INPUT_ID, T._("Ping"), description: T._("Checks if the device can be reached"), legacyName: LEGACY_PING_NAME)
                       .AddOutput(PING_OUTPUT_ID, T._("Ping"), EWellKnownInputType.String, description: T._("The result of the last ping"), legacyName: LEGACY_PING_NAME);

            // Registers with the same name shared the output of the first one
            var legacyNames = new HashSet<string>(StringComparer.InvariantCultureIgnoreCase);
            foreach (var (register, outputID) in _outputIDs)
                _ = builder.AddOutput(outputID, register.Name, GetIoType(register), legacyName: legacyNames.Add(register.Name) ? register.Name : null);

            _ = builder.WithHideablePorts(GetDefaultHiddenPortIDs());
        }

        protected override void OnAddedToGraph()
        {
            ChangeAddress();
            AssignRegisterEvents(true);
            ModbusManager.getInstance().AddMasterRemoteDevice(_device);
        }

        protected override void OnRemovedFromGraph() => ReleaseDevice();

        protected override void DisposeHook() => ReleaseDevice();

        protected override void OnSettingChanged(string settingID) => ChangeAddress();

        protected override void OnInputChanged(INodeInput input)
        {
            if ((input.ID == PING_INPUT_ID) && true.Equals(input.Value))
                Task.Run(Ping);
        }

        protected override void Process()
        {
            foreach (var (outputID, value) in _outputValues)
                GetOutput(outputID).Value = value;
        }

        private static EWellKnownInputType GetIoType(AbstractModbusMaster.AbstractModbusRegister register)
        {
            return register switch
            {
                AbstractModbusMaster.BoolModbusRegister => EWellKnownInputType.Bool,
                AbstractModbusMaster.ASCIIModbusRegister => EWellKnownInputType.String,
                _ => EWellKnownInputType.Numeric
            };
        }

        private static object GetOutputValue(AbstractModbusMaster.AbstractModbusRegister register)
        {
            return register switch
            {
                AbstractModbusMaster.BoolModbusRegister boolRegister => boolRegister.BoolValue,
                AbstractModbusMaster.ASCIIModbusRegister asciiRegister => asciiRegister.ASCIIValue.ToString(),
                _ => Convert.ToDouble(register.Value)
            };
        }

        private string[] GetDefaultHiddenPortIDs()
        {
            if (DefaultVisibleAddresses is not { } visibleAddresses)
                return Array.Empty<string>();

            return _outputIDs.Where(pair => !visibleAddresses.Contains(pair.Key.Address)).Select(pair => pair.Value).ToArray();
        }

        private void ChangeAddress()
        {
            var ipAddress = GetSetting<string>(IP_ADDRESS_ID);
            var port = (ushort)GetSetting<int>(PORT_ID);
            if ((ipAddress != _device.IPAddress) || (port != _device.Port))
                _device.SetIPAddress(ipAddress, port);
        }

        private void ReleaseDevice()
        {
            ModbusManager.getInstance().RemoveMasterRemoteDevice(_device);
            AssignRegisterEvents(false);
        }

        private void AssignRegisterEvents(bool register)
        {
            foreach (var deviceRegister in _device.Registers)
            {
                deviceRegister.ValueChanged -= DeviceRegister_ValueChanged;
                if (register)
                    deviceRegister.ValueChanged += DeviceRegister_ValueChanged;
            }
        }

        private void DeviceRegister_ValueChanged(object? sender, EventArgs args)
        {
            if (sender is AbstractModbusMaster.AbstractModbusRegister register)
                ShowValue(_outputIDs[register], GetOutputValue(register));
        }

        private void Ping()
        {
            var status = IPStatus.Unknown;
            try
            {
                using var ping = new Ping();
                status = ping.Send(_device.IPAddress, PING_TIMEOUT_MS).Status;
            }
            catch (Exception ex)
            {
                log.ErrorOrDebug(ex);
            }

            ShowValue(PING_OUTPUT_ID, status.ToString());
        }

        private void ShowValue(string outputID, object value)
        {
            if (_outputValues.TryGetValue(outputID, out var oldValue) && value.Equals(oldValue))
                return;

            _outputValues[outputID] = value;
            RequestProcess();
        }
    }
}
