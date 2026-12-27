using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class Earthshaker : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_2136_shcolo";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.EARTHSHAKER.name");
    public override int MinInitialHp => 90;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 75f / 30f;

    protected internal override Task EnterDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Apply<CollapsePower>(new ThrowingPlayerChoiceContext(), actor.Creature, 1, actor.Creature, null);

    protected internal override Task LeaveDisguise(BlackFlowSpireEnemyModel actor) =>
        actor.Creature.GetPower<CollapsePower>() is { } power ? PowerCmd.Remove(power) : Task.CompletedTask;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        static void Slam(AttackCommand command) => command.WithAttackerAnim("Attack", 74f / 30f);
        MoveState Shockwave(string id, int damage) => new(id, _ =>
        {
            var attack = DamageCmd.Attack(damage).FromMonster(actor);
            Slam(attack);
            var targets = actor.CombatState.Creatures.Where(c => c != actor.Creature && c.IsAlive)
                .OrderBy(c => c.CombatId).ToArray();
            BlackFlowSpireAttackTargetsPatch.LockedGroups.Set(attack, targets);
            return attack.Execute(null);
        }, new SingleAttackIntent(damage));

        var step = Shockwave("STEP_MOVE", 8);
        var hit = actor.SingleTargetAttack("HEAVY_MOVE", () => 12, presentation: Slam);
        var quake = Shockwave("QUAKE_MOVE", 16);
        step.FollowUpState = hit;
        hit.FollowUpState = quake;
        quake.FollowUpState = step;
        return new MonsterMoveStateMachine([step, hit, quake], step);
    }
}
