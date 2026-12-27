using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SlumberCompanion : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10107_mjcdog_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SLUMBER_COMPANION.name");
    public override int MinInitialHp => 50;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private Creature? Sleeper() => CombatState.Enemies
        .Where(c => c != Creature && c.IsHittable && (c.HasPower<AsleepPower>() || c.HasPower<HerdRestPower>()))
        .OrderBy(c => c.CombatId).FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 10,
            presentation: a => a.WithAttackerAnim("Attack", 42f / 30f), additionalIntents: [new DebuffIntent()]);
        var carry = new MoveState("CARRY_MOVE", async _ =>
        {
            if (Sleeper() is { } ally)
            {
                await PowerCmd.Apply<SlumberCarryPower>(new ThrowingPlayerChoiceContext(), ally, 1, Creature, null);
                if (ally.HasPower<SlumberCarryPower>())
                {
                    (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("B_", "AtoB");
                    return;
                }
            }
            await Guard();
        }, new BuffIntent());
        var guard = new MoveState("GUARD_MOVE", _ => Guard(), new DefendIntent());
        var choose = new ConditionalBranchState("CHECK_SLEEPERS");
        choose.AddState(carry, () => Sleeper() != null);
        choose.AddState(guard, () => true);
        bite.FollowUpState = choose;
        carry.FollowUpState = guard.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite, carry, guard, choose], bite);
    }

    private Task Guard() => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null);

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        if (command.Results.SelectMany(hit => hit).FirstOrDefault(r => r.UnblockedDamage > 0)?.Receiver is { IsAlive: true } victim)
            await BlackFlowSpireElementalInjuryPower.Inflict<NervousInjuryPower>(choiceContext, victim, 1, Creature);
    }
}
