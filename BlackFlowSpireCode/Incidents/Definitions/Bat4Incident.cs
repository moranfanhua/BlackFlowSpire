using BlackFlowSpire.Abstract.Incidents;

namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Bat4Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "bat4";
    public override int Order => 18;
    public override string Background => "pic_rogue_6_4";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1]), new(2, "unknown", [2]), new(4, "leave", [], HalfGold: true)],
        [1] = [new(3, "unknown", [], Battle: "PARTNER_MEETING")],
        [2] = [new(5, "unknown", [], Battle: "PARTNER_MEETING", Emergency: true)]
    };
}
