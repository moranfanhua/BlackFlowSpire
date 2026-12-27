using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class RepairAssistant : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10073_mpcar";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.REPAIR_ASSISTANT.name");
    public override int MinInitialHp => 16;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Repair = "REPAIR_MOVE";
    private const string Guard = "GUARD_MOVE";
    private const string Crash = "CRASH_MOVE";

    private Creature? Terminal => CombatState.Enemies
        .Where(enemy => enemy.IsAlive && enemy.Monster is MealTerminal)
        .OrderByDescending(enemy => enemy.MaxHp - enemy.CurrentHp)
        .ThenBy(enemy => enemy.CombatId)
        .FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var search = new MoveState("SEARCH_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var service = new ConditionalBranchState("CHECK_TERMINAL");
        var repair = new MoveState(Repair, async _ =>
        {
            if (Terminal is not { } terminal)
            {
                await Defend();
                return;
            }
            await CreatureCmd.TriggerAnim(Creature, "Attack", 14f / 30f);
            await CreatureCmd.Heal(terminal, 6);
        }, new HealIntent());
        var guard = new MoveState(Guard, _ => Defend(), new DefendIntent());
        var crash = SingleTargetAttack(Crash, () => 6,
            presentation: attack => attack.WithAttackerAnim("Attack", 14f / 30f));
        search.FollowUpState = service;
        service.AddState(repair, () => Terminal != null);
        service.AddState(guard, () => true);
        repair.FollowUpState = guard.FollowUpState = crash;
        crash.FollowUpState = crash;
        return new MonsterMoveStateMachine([search, service, repair, guard, crash], search);
    }

    private Task Defend() => CreatureCmd.GainBlock(Creature, 4, ValueProp.Unpowered, null);

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (!wasRemovalPrevented && creature.Monster is MealTerminal && Creature.IsAlive &&
            NextMove?.Id == Repair && Terminal == null && MoveStateMachine?.States[Guard] is MoveState guard)
            SetMoveImmediate(guard, forceTransition: true);
        return Task.CompletedTask;
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command) =>
        IsPerformingMove && NextMove.Id == Crash && command.Attacker == Creature && Creature.IsAlive
            ? CreatureCmd.Kill(Creature, force: true) : Task.CompletedTask;
}
