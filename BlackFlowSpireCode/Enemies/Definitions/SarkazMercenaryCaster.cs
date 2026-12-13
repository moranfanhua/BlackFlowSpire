using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Commands;

using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazMercenaryCaster : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1085_sotiwz_3";
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("ENEMIES.SARKAZ_MERCENARY_CASTER.name");
    public override int MinInitialHp => 33;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bolt = SingleTargetAttack("BOLT_MOVE", () => 6, presentation: attack => attack.WithAttackerAnim(null, 0));
        var chant = new MoveState("CHANT_MOVE", _ => Task.CompletedTask, new UnknownIntent());
        var burst = new MoveState("BURST_MOVE", async _ =>
            await DamageCmd.Attack(11).FromMonster(this).WithAttackerAnim(null, 0).Execute(null), new SingleAttackIntent(11));
        bolt.FollowUpState = chant;
        chant.FollowUpState = burst;
        burst.FollowUpState = bolt;
        return new MonsterMoveStateMachine([bolt, chant, burst], bolt);
    }
}
