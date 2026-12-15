using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Abstract.Stages;

// INKLETS provides a native room with free placement for custom formations.
public abstract class BlackFlowSpireForestStageVersion(string stageId, bool emergency)
    : BlackFlowSpireStageVersionDefinition
{
    protected bool IsEmergency => emergency;
    public override string Id => stageId + (emergency ? ".EMERGENCY" : ".NORMAL");
    public override string SourceEncounterId => "ENCOUNTER.INKLETS_NORMAL";
    public override string TitleKey => $"BLACK_FLOW_SPIRE.MAP.STAGE.{stageId}.title";
    public override string DescriptionKey => $"BLACK_FLOW_SPIRE.MAP.STAGE.{stageId}."
        + (emergency ? "emergency" : "description");

    protected static BlackFlowSpireEnemySlot Enemy(string id) =>
        new("MONSTER.BLACK_FLOW_SPIRE_MONSTER_" + id, null);
}
