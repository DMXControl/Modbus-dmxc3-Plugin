namespace org.dmxc.lumos.Kernel.Modbus
{
    public abstract partial class AbstractModbusMaster
    {
        public sealed class EnumModbusRegister : AbstractModbusRegister
        {
            private int _value;

            public override object Value
            {
                get { return _value; }
            }

            public EnumModbusRegister(ushort address, string name = null) : base(address, 1, name)
            {
            }

            internal override void processNewValues(int[] values)
            {
                _value = values[0];
                base.processNewValues(values);
            }
        }
    }
}