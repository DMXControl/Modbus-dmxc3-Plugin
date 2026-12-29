using T = LumosLIB.Tools.I18n.DummyT;

namespace org.dmxc.lumos.Kernel.Modbus.Nodes
{
    /// <summary>
    /// The measured values of a SOCOMEC DIRIS 40 or 41
    /// </summary>
    public sealed class SOCOMECPowerMeasurementNode : AbstractModbusMasterNode
    {
        public const string TYPE_ID = "SocomecPowerMeasurement";
        public const string LEGACY_TYPE_ID = "__SOCOMECPowerMeasurement";

        private static readonly ushort[] defaultVisibleAddresses =
        {
            0xC550, 0xC552, 0xC554, 0xC556, 0xC558, 0xC55A, 0xC55C, 0xC55E, 0xC560, 0xC562, 0xC564, 0xC566
        };

        public SOCOMECPowerMeasurementNode()
            : base(TYPE_ID, LEGACY_TYPE_ID, T._("SOCOMECPowerMeasurement"), new SOCOMEC_Ethernetgateway_DIRIS_40_DIRIS_41("192.168.1.19"))
        {
        }

        protected override IReadOnlyCollection<ushort> DefaultVisibleAddresses => defaultVisibleAddresses;
    }
}
