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
public sealed class SarkazCenturion : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1501_demonk";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_CENTURION.name");
    public override int MinInitialHp => 54;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var sweep = actor.MultiTargetAttack("SWEEP_MOVE", () => 9, 2, SarkazVisuals.Sweep);
        var guard = actor.SingleTargetAttack("GUARDED_SLASH_MOVE", () => 8, presentation: attack =>
        {
            SarkazVisuals.Sweep(attack);
            attack.BeforeDamage(() => CreatureCmd.GainBlock(actor.Creature, 8, ValueProp.Unpowered, null));
        }, additionalIntents: [new DefendIntent()]);
        sweep.FollowUpState = guard;
        guard.FollowUpState = sweep;
        return new MonsterMoveStateMachine([sweep, guard], sweep);
    }
}
