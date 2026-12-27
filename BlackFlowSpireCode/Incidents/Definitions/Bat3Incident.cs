using BlackFlowSpire.Abstract.Incidents;

namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Bat3Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "bat3";
    public override int Order => 17;
    public override string Background => "pic_rogue_6_3";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1]), new(2, "unknown", [2]), new(4, "leave", [])],
        [1] = [new(3, "unknown", [], Battle: "GRAND_OPENING")],
        [2] = [new(5, "unknown", [], Battle: "GRAND_OPENING", Emergency: true)]
    };
}
