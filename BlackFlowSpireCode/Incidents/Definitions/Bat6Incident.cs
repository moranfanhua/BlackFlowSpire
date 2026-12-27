using BlackFlowSpire.Abstract.Incidents;

namespace BlackFlowSpire.Incidents.Definitions;

internal class Bat6Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "bat6";
    public override int Order => 20;
    public override string Background => "pic_rogue_6_6";
    public override bool Repeatable => false;
    public override int MaxAct => 3;

    public override bool IsEligible(Map.Models.BlackFlowSpireMap map, IReadOnlySet<string> seen) =>
        map.IsPortal == (Id == "bat6b") && base.IsEligible(map, seen);

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [2, 3, 4, 5, 6]), new(2, "leave", [])],
        [2] = [new(3, "rogue_6_gold", [], new(Gold: 50))],
        [3] = [new(4, "unknown", [], new(Collectibles: 1))],
        [4] = [new(5, "unknown", [8, 9, 10, 11, 12])],
        [5] = [new(6, "unknown", [], Battle: "NEXT_FLOOR")],
        [6] = [new(7, "unknown", [8, 9, 10, 11, 12]), new(8, "leave", [])],
        [8] = [new(9, "rogue_6_gold", [], new(Gold: 50))],
        [9] = [new(10, "unknown", [], new(Collectibles: 1))],
        [10] = [new(11, "unknown", [13, 14, 15, 16, 17])],
        [11] = [new(12, "unknown", [], Battle: "NEXT_FLOOR")],
        [12] = [new(13, "unknown", [13, 14, 15, 16, 17]), new(8, "leave", [])],
        [13] = [new(14, "rogue_6_gold", [], new(Gold: 50))],
        [14] = [new(15, "unknown", [], new(Collectibles: 1))],
        [15] = [new(16, "unknown", [18, 19, 20, 21, 22])],
        [16] = [new(17, "unknown", [], Battle: "NEXT_FLOOR")],
        [17] = [new(18, "unknown", [18, 19, 20, 21, 22]), new(8, "leave", [])],
        [18] = [new(19, "rogue_6_gold", [], new(Gold: 50))],
        [19] = [new(20, "unknown", [], new(Collectibles: 1))],
        [20] = [new(21, "unknown", [22])],
        [21] = [new(22, "unknown", [], Battle: "NEXT_FLOOR")],
    };
}
