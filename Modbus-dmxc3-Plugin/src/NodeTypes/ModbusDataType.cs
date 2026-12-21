using LumosProtobuf.Input;

namespace org.dmxc.lumos.Kernel.Modbus.NodeTypes
{
    /// <summary>
    /// A type of the values in the coils or holding registers of the Modbus server.
    /// A value occupies <see cref="Size"/> coils or registers and starts only at addresses, which are a multiple of it.
    /// </summary>
    public sealed class ModbusDataType
    {
        public static readonly ModbusDataType Coil = new ModbusDataType("Coil", 1, EWellKnownInputType.Bool, null, null);
        public static readonly ModbusDataType Short = new ModbusDataType("Short", 1, EWellKnownInputType.Numeric, short.MinValue, short.MaxValue);
        public static readonly ModbusDataType UShort = new ModbusDataType("UShort", 1, EWellKnownInputType.Numeric, ushort.MinValue, ushort.MaxValue);
        public static readonly ModbusDataType Int = new ModbusDataType("Int", 2, EWellKnownInputType.Numeric, int.MinValue, int.MaxValue);
        public static readonly ModbusDataType UInt = new ModbusDataType("UInt", 2, EWellKnownInputType.Numeric, uint.MinValue, uint.MaxValue);
        public static readonly ModbusDataType Float = new ModbusDataType("Float", 2, EWellKnownInputType.Numeric, float.MinValue, float.MaxValue);
        public static readonly ModbusDataType Long = new ModbusDataType("Long", 4, EWellKnownInputType.Numeric, long.MinValue, long.MaxValue);
        public static readonly ModbusDataType ULong = new ModbusDataType("ULong", 4, EWellKnownInputType.Numeric, ulong.MinValue, ulong.MaxValue);
        public static readonly ModbusDataType Double = new ModbusDataType("Double", 4, EWellKnownInputType.Numeric, null, null);

        public static IReadOnlyList<ModbusDataType> All { get; } = new[] { Coil, Short, UShort, Int, UInt, Float, Long, ULong, Double };

        private ModbusDataType(string name, ushort size, EWellKnownInputType ioType, double? min, double? max)
        {
            Name = name;
            Size = size;
            IoType = ioType;
            Min = min;
            Max = max;
        }

        /// <summary>
        /// The name, which is also the ID of its node type, so it never changes
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// The number of coils or registers, which a value occupies
        /// </summary>
        public ushort Size { get; }

        public EWellKnownInputType IoType { get; }

        public double? Min { get; }

        public double? Max { get; }
    }
}
