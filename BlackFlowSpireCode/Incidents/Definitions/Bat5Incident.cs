using BlackFlowSpire.Abstract.Incidents;

namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Bat5Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "bat5";
    public override int Order => 19;
    public override string Background => "pic_rogue_6_5";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1]), new(2, "leave", [])],
        [1] = [new(3, "rogue_6_gold", [5], GoldCost: 10), new(4, "unknown", [3]), new(6, "leave", [])],
        [3] = [new(5, "unknown", [], Battle: "LAKE_NIGHTMARE")],
        [5] = [new(7, "rogue_6_gold", [6], GoldCost: 10), new(4, "unknown", [3]), new(6, "leave", [])],
        [6] = [new(8, "rogue_6_gold", [7, 8], GoldCost: 10), new(4, "unknown", [3]), new(6, "leave", [])],
        [7] = [new(9, "unknown", [], Battle: "LAKE_NIGHTMARE", Emergency: true)],
        [8] = [new(10, "unknown", [], new(Collectibles: 1))]
    };
}
