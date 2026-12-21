using LumosLIB.Tools;
using LumosProtobuf.Input;

namespace org.dmxc.lumos.Kernel.Modbus.NodeTypes
{
    /// <summary>
    /// A type of the values in the coils or holding registers of the Modbus server.
    /// A value occupies <see cref="Size"/> coils or registers and starts only at addresses, which are a multiple of it.
    /// </summary>
    public sealed class ModbusDataType
    {
        public static readonly ModbusDataType Coil = new ModbusDataType("Coil", 1, EWellKnownInputType.Bool, null, null,
            address => ModbusManager.GetCoils(address, 1)[0], WriteCoil);

        public static readonly ModbusDataType Short = new ModbusDataType("Short", 1, EWellKnownInputType.Numeric, short.MinValue, short.MaxValue,
            address => (double)ModbusManager.GetHoldingRegisterShort(address),
            (address, value) => WriteSigned(value, short.MinValue, short.MaxValue, number => ModbusManager.SetHoldingRegister(address, (short)number)));

        public static readonly ModbusDataType UShort = new ModbusDataType("UShort", 1, EWellKnownInputType.Numeric, ushort.MinValue, ushort.MaxValue,
            address => (double)ModbusManager.GetHoldingRegisterUShort(address),
            (address, value) => WriteUnsigned(value, ushort.MaxValue, number => ModbusManager.SetHoldingRegister(address, (ushort)number)));

        public static readonly ModbusDataType Int = new ModbusDataType("Int", 2, EWellKnownInputType.Numeric, int.MinValue, int.MaxValue,
            address => (double)ModbusManager.GetHoldingRegisterInt(address),
            (address, value) => WriteSigned(value, int.MinValue, int.MaxValue, number => ModbusManager.SetHoldingRegister(address, (int)number)));

        public static readonly ModbusDataType UInt = new ModbusDataType("UInt", 2, EWellKnownInputType.Numeric, uint.MinValue, uint.MaxValue,
            address => (double)ModbusManager.GetHoldingRegisterUInt(address),
            (address, value) => WriteUnsigned(value, uint.MaxValue, number => ModbusManager.SetHoldingRegister(address, (uint)number)));

        public static readonly ModbusDataType Float = new ModbusDataType("Float", 2, EWellKnownInputType.Numeric, float.MinValue, float.MaxValue,
            address => (double)ModbusManager.GetHoldingRegisterFloat(address),
            (address, value) => WriteFloatingPoint(value, number => ModbusManager.SetHoldingRegister(address, ToFloat(number))));

        public static readonly ModbusDataType Long = new ModbusDataType("Long", 4, EWellKnownInputType.Numeric, long.MinValue, long.MaxValue,
            address => (double)ModbusManager.GetHoldingRegisterLong(address),
            (address, value) => WriteSigned(value, long.MinValue, long.MaxValue, number => ModbusManager.SetHoldingRegister(address, number)));

        public static readonly ModbusDataType ULong = new ModbusDataType("ULong", 4, EWellKnownInputType.Numeric, ulong.MinValue, ulong.MaxValue,
            address => (double)ModbusManager.GetHoldingRegisterULong(address),
            (address, value) => WriteUnsigned(value, ulong.MaxValue, number => ModbusManager.SetHoldingRegister(address, number)));

        public static readonly ModbusDataType Double = new ModbusDataType("Double", 4, EWellKnownInputType.Numeric, null, null,
            address => ModbusManager.GetHoldingRegisterDouble(address),
            (address, value) => WriteFloatingPoint(value, number => ModbusManager.SetHoldingRegister(address, number)));

        public static IReadOnlyList<ModbusDataType> All { get; } = new[] { Coil, Short, UShort, Int, UInt, Float, Long, ULong, Double };

        private readonly Func<ushort, object> _read;
        private readonly Func<ushort, object?, bool> _tryWrite;

        private ModbusDataType(string name, ushort size, EWellKnownInputType ioType, double? min, double? max,
            Func<ushort, object> read, Func<ushort, object?, bool> tryWrite)
        {
            Name = name;
            Size = size;
            IoType = ioType;
            Min = min;
            Max = max;
            _read = read;
            _tryWrite = tryWrite;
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

        public bool IsCoil => ReferenceEquals(this, Coil);

        /// <returns>The value at the address: a bool for coils, a double for the numbers</returns>
        public object Read(ushort address) => _read(address);

        /// <summary>
        /// Writes the value to the address, limited to the range of the type
        /// </summary>
        /// <returns>False, if the value can't be converted into the type</returns>
        public bool TryWrite(ushort address, object? value) => _tryWrite(address, value);

        private static bool WriteCoil(ushort address, object? value)
        {
            if (!LumosTools.TryConvertToBool(value, out var isOn))
                return false;

            ModbusManager.SetCoils(address, isOn);
            return true;
        }

        private static bool WriteSigned(object? value, long min, long max, Action<long> write)
        {
            if (!LumosTools.TryConvertToInt64(value, out var number))
                return false;

            write(Math.Clamp(number, min, max));
            return true;
        }

        private static bool WriteUnsigned(object? value, ulong max, Action<ulong> write)
        {
            if (LumosTools.TryConvertToUInt64(value, out var number))
            {
                write(Math.Min(number, max));
                return true;
            }

            if (LumosTools.TryConvertToInt64(value, out var negativeNumber) && (negativeNumber < 0))
            {
                write(0);
                return true;
            }

            return false;
        }

        private static float ToFloat(double number) => (float)Math.Clamp(number, float.MinValue, float.MaxValue);

        private static bool WriteFloatingPoint(object? value, Action<double> write)
        {
            if (!LumosTools.TryConvertToDouble(value, out var number))
                return false;

            write(number);
            return true;
        }
    }
}
