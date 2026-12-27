using BlackFlowSpire.Abstract.Incidents;

namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Bat1Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "bat1";
    public override int Order => 15;
    public override string Background => "pic_rogue_6_1";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1]), new(2, "leave", [])],
        [1] = [new(3, "unknown", [], Battle: "STRANGE_COMPANION")]
    };
}
