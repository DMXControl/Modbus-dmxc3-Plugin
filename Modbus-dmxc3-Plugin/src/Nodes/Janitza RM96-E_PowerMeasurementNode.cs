using T = LumosLIB.Tools.I18n.DummyT;

namespace org.dmxc.lumos.Kernel.Modbus.Nodes
{
    /// <summary>
    /// The measured values of a Janitza RM96-E
    /// </summary>
    public sealed class Janitza_RM96_E_PowerMeasurementNode : AbstractModbusMasterNode
    {
        public const string TYPE_ID = "JanitzaRm96EPowerMeasurement";
        public const string LEGACY_TYPE_ID = "__Janitza_RM96_E_PowerMeasurement";

        public Janitza_RM96_E_PowerMeasurementNode()
            : base(TYPE_ID, LEGACY_TYPE_ID, T._("Janitza RM96-E PowerMeasurement"), new Janitza_RM96_E("192.168.200.9"))
        {
        }
    }
}
