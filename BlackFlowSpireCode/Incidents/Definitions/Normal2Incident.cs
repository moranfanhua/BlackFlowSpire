using BlackFlowSpire.Abstract.Incidents;

namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Normal2Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "normal2";
    public override int Order => 22;
    public override string Background => "pic_rogue_6_15";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [], new(FixedCollectible: 209), RequiresCageController: true),
            new(2, "unknown", [], Battle: "BLACK_BIRTH"),
            new(3, "leave", [], LifeCost: 3, Nonlethal: true)]
    };
}
