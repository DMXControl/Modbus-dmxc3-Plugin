using T = LumosLIB.Tools.I18n.DummyT;

namespace org.dmxc.lumos.Kernel.Modbus.Nodes
{
    /// <summary>
    /// The state of an uninterruptible power supply of APC
    /// </summary>
    public sealed class APCUPSNode : AbstractModbusMasterNode
    {
        public const string TYPE_ID = "ApcUps";
        public const string LEGACY_TYPE_ID = "__APCUPS";

        private static readonly ushort[] defaultVisibleAddresses = { 4, 5, 6, 7, 8, 15, 16, 17, 18 };

        public APCUPSNode()
            : base(TYPE_ID, LEGACY_TYPE_ID, T._("APCUPS"), new APC_MGEGalaxy3500_SmartUPSVT_SmartUPS("192.168.11.200"))
        {
        }

        protected override IReadOnlyCollection<ushort> DefaultVisibleAddresses => defaultVisibleAddresses;
    }
}
