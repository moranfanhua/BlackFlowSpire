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
public sealed class TiacauhSpearThrower : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1094_ccspm";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TIACAUH_SPEAR_THROWER.name");
    public override int MinInitialHp => 25;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 35f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spear = SingleTargetAttack("SPEAR_MOVE", () => 4, hits: 2,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 14f / 30f));
        var aim = new MoveState("AIM_MOVE", _ => CreatureCmd.GainBlock(Creature, 5, ValueProp.Unpowered, null),
            new DefendIntent());
        spear.FollowUpState = aim;
        aim.FollowUpState = spear;
        return new MonsterMoveStateMachine([spear, aim], spear);
    }
}
