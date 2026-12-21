using LumosLIB.Kernel;
using LumosLIB.Kernel.Log;
using LumosLIB.Tools;
using LumosProtobuf;
using LumosProtobuf.Input;
using org.dmxc.lumos.Kernel.Modbus;
using System.Net;
using System.Net.NetworkInformation;
using T = LumosLIB.Tools.I18n.DummyT;

namespace org.dmxc.lumos.Kernel.Input.v2.Worker
{
    public abstract class AbstractModbusMasterNode : AbstractNode
    {
        protected static readonly ILumosLog log = LumosLogger.getInstance(typeof(AbstractModbusMasterNode));

        private const string P_IPADDRESS = "IPAddress";
        private const string P_PORT = "Port";
        private const string PING_OUTPUT_ID = "TG2OYS50Q2UQ";
        private const string PING_INPUT_ID = "FMJRM0D0UGBY";
        private const string REGISTER_OUTPUT_ID_PREFIX = "KGZU067STMC5";

        private IGraphNodeInputPort inputPing;
        private IGraphNodeOutputPort outputPing;

        private List<Pair<IGraphNodeOutputPort, AbstractModbusMaster.AbstractModbusRegister>> outputRegisters =
            new List<Pair<IGraphNodeOutputPort, AbstractModbusMaster.AbstractModbusRegister>>();

        protected IReadOnlyList<Pair<IGraphNodeOutputPort, AbstractModbusMaster.AbstractModbusRegister>> OutputRegisters
        {
            get { return this.outputRegisters.AsReadOnly(); }
        }

        protected abstract AbstractModbusMaster ModbusMaster { get; }

        public AbstractModbusMasterNode(GraphNodeID id, string name, string type, ParameterCategory cat)
            : base(id, type, cat)
        {
            this.Name = name;

            if (ModbusMaster == null)
                throw new InvalidOperationException("Abstract ModbusMaster has to be != null");
        }

        protected override void OnAddedToGraph()
        {
            base.OnAddedToGraph();
            AssignEvents(true);
        }

        protected override void OnRemovedFromGraph()
        {
            base.OnRemovedFromGraph();
            AssignEvents(false);
        }

        public override void AddDefaultPorts()
        {
            outputPing = GetOrAddOutputPort(PING_OUTPUT_ID, EWellKnownInputType.String, "Ping");
            outputPing.ShortName = T._("Ping");

            inputPing = GetOrAddInputPort(PING_INPUT_ID, EWellKnownInputType.Trigger, "Ping");
            inputPing.ShortName = T._("Ping");
            inputPing.ShowAsParameter = false;

            foreach (var abstractModbusRegister in ModbusMaster.Registers)
            {
                var outputID = $"{REGISTER_OUTPUT_ID_PREFIX}_{abstractModbusRegister.Address}_{abstractModbusRegister.Name}";
                var output = GetOrAddOutputPort(outputID, GetIoType(abstractModbusRegister), abstractModbusRegister.Name);
                output.ShortName = T._(abstractModbusRegister.Name);
                outputRegisters.Add(
                    new Pair<IGraphNodeOutputPort, AbstractModbusMaster.AbstractModbusRegister>(output,
                        abstractModbusRegister));
            }
        }

        protected override void DisposeHook()
        {
            base.DisposeHook();
            AssignEvents(false);
        }

        private static EWellKnownInputType GetIoType(AbstractModbusMaster.AbstractModbusRegister register)
        {
            switch (register)
            {
                case AbstractModbusMaster.BoolModbusRegister:
                    return EWellKnownInputType.Bool;
                case AbstractModbusMaster.AbstractNumericModbusRegister:
                    return EWellKnownInputType.Numeric;
                default:
                    return EWellKnownInputType.Any;
            }
        }

        private void AssignEvents(bool register)
        {
            if (register)
            {
                ModbusManager.getInstance().AddMasterRemoteDevice(ModbusMaster);
                if (inputPing is not null)
                    inputPing.InputValueChanged += InputPing_InputValueChanged;
            }
            else
            {
                ModbusManager.getInstance().RemoveMasterRemoteDevice(ModbusMaster);
                if (inputPing is not null)
                    inputPing.InputValueChanged -= InputPing_InputValueChanged;
            }

            lock (outputRegisters)
            {
                foreach (var abstractModbusRegister in outputRegisters.Select(outputRegister => outputRegister.Right))
                {
                    if (register)
                        abstractModbusRegister.ValueChanged += Register_ValueChanged;
                    else
                        abstractModbusRegister.ValueChanged -= Register_ValueChanged;
                }
            }
        }

        private void InputPing_InputValueChanged(GraphNodeID nodeID, string portID, object value)
        {
            if (!true.Equals(value))
                return;

            Task.Run(() =>
            {
                using var ping = new Ping();
                PingReply pingResult = ping.Send(ModbusMaster.IPAddress, 200);
                var status = pingResult.Status.ToString();
                if (!status.Equals(outputPing.Value))
                {
                    outputPing.Value = status;
                    this.OnProcessRequested();
                }
            });
        }

        private void Register_ValueChanged(object? sender, EventArgs args)
        {
            if (sender is not AbstractModbusMaster.AbstractModbusRegister abstractModbusRegister)
                return;

            IGraphNodeOutputPort? output;
            lock (outputRegisters)
                output = outputRegisters.FirstOrDefault(outputRegister => outputRegister.Right == abstractModbusRegister)?.Left;

            if ((output is not null) && !Equals(output.Value, abstractModbusRegister.Value))
            {
                output.Value = abstractModbusRegister.Value;
                this.OnProcessRequested();
            }
        }
        #region Parameters

        protected override IEnumerable<GenericParameter> ParametersInternal
        {
            get
            {
                yield return new GenericParameter(P_IPADDRESS, GraphNodeParameters.GraphNodeParameterType, typeof(string));
                yield return new GenericParameter(P_PORT, GraphNodeParameters.GraphNodeParameterType, typeof(ushort));
            }
        }
        protected override object getParameterInternal(GenericParameter parameter)
        {
            switch (parameter.Name)
            {
                case P_IPADDRESS: return this.ModbusMaster.IPAddress;
                case P_PORT: return this.ModbusMaster.Port;
            }
            return base.getParameterInternal(parameter);
        }

        protected override bool setParameterInternal(GenericParameter parameter, object value)
        {
            switch (parameter.Name)
            {
                case P_IPADDRESS:
                    if (!this.ModbusMaster.IPAddress.Equals((string)value))
                        this.ModbusMaster.SetIPAddress((string)value, this.ModbusMaster.Port);
                    return true;
                case P_PORT:
                    if (!this.ModbusMaster.Port.Equals((ushort)value))
                        this.ModbusMaster.SetIPAddress(this.ModbusMaster.IPAddress, (ushort)value);
                    return true;
            }
            return base.setParameterInternal(parameter, value);
        }

        protected override bool testParameterInternal(GenericParameter parameter, object value)
        {
            switch (parameter.Name)
            {
                case P_IPADDRESS:
                    IPAddress address;
                    if (value is string)
                        if (IPAddress.TryParse((string)value, out address))
                        {
                            return true;
                        }

                    return false;
                case P_PORT:
                    return value is ushort;
            }

            return base.testParameterInternal(parameter, value);
        }
        #endregion
    }
}
