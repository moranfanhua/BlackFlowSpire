using BlackFlowSpire.Abstract.Incidents;

namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Bat2Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "bat2";
    public override int Order => 16;
    public override string Background => "pic_rogue_6_2";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1]), new(2, "leave", [])],
        [1] = [new(3, "unknown", [], Battle: "SECURITY_MEASURES")]
    };
}
