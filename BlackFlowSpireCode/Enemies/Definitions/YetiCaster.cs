using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class YetiCaster : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1068_snmage";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.YETI_CASTER.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Burst = "ICE_BURST_MOVE";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState Bolt(string id) => SingleTargetAttack(id, () => 8, presentation: Animate);
        var first = Bolt("ICE_BOLT_MOVE");
        var second = Bolt("SECOND_ICE_BOLT_MOVE");
        var burst = new MoveState(Burst, _ => DamageCmd.Attack(10).FromMonster(this)
            .WithAttackerAnim("Attack", 20f / 30f).Execute(null), new SingleAttackIntent(10), new ColdPower.ChillIntent());
        first.FollowUpState = second;
        second.FollowUpState = burst;
        burst.FollowUpState = first;
        return new MonsterMoveStateMachine([first, second, burst], first);
    }

    private static void Animate(AttackCommand attack) => attack.WithAttackerAnim("Attack", 20f / 30f);

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command) =>
        IsPerformingMove && command.Attacker == Creature && NextMove.Id == Burst
            ? ColdPower.ChillTargets(choiceContext, command, Creature) : Task.CompletedTask;
}
