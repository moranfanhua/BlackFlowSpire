using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TacticalCrossbowman : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1141_merbow";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TACTICAL_CROSSBOWMAN.name");
    public override int MinInitialHp => 40;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 31f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var call = new MoveState("CALL_MOVE", async _ =>
        {
            await CreatureCmd.TriggerAnim(Creature, "Skill", 0f);
            await SummonUnique<FragmentDrone>();
        }, new SummonIntent());
        var fire = SingleTargetAttack("FIRE_MOVE", () => 6, hits: 2, presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        var aim = new MoveState("AIM_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null),
            new DefendIntent());
        call.FollowUpState = fire;
        fire.FollowUpState = aim;
        aim.FollowUpState = fire;
        return new MonsterMoveStateMachine([call, fire, aim], call);
    }
}
