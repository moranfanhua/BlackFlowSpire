using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

public abstract class SanktaBeast : BlackFlowSpireEnemyModel
{
    private enum FearState { Ready, Pending, Spent }
    private FearState _fear;
    protected virtual bool Flies => true;

    public override Task AfterAddedToRoom() => Flies
        ? PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null)
        : Task.CompletedTask;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (_fear != FearState.Ready || creature != Creature || !creature.IsAlive || delta >= 0 ||
            creature.CurrentHp * 2 > creature.MaxHp) return Task.CompletedTask;

        _fear = FearState.Pending;
        return TryFrighten();
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == CombatSide.Player ? TryFrighten() : Task.CompletedTask;

    private async Task TryFrighten()
    {
        // Temporary stun and arrival states cannot be used as a recovery move.
        if (_fear != FearState.Pending || !Creature.IsAlive || IsPerformingMove ||
            NextMove is not { CanTransitionAway: true } move ||
            move.Intents.Any(intent => intent is StunIntent) ||
            MoveStateMachine?.States.GetValueOrDefault(move.Id) != move) return;

        await CreatureCmd.Stun(Creature, move.Id);
        if (NextMove.Intents.Any(intent => intent is StunIntent))
            _fear = FearState.Spent;
    }
}

[RegisterMonster]
public sealed class SanktaWing : SanktaBeast
{
    public override string SourceEnemyId => "enemy_10083_hlbird";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SANKTA_WING.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var thrust = SingleTargetAttack("THRUST_MOVE", () => 11, presentation: a => a.WithAttackerAnim("Attack", 0.2f));
        var dive = SingleTargetAttack("DIVE_MOVE", () => 15, presentation: a => a.WithAttackerAnim("Attack", 0.3f));
        thrust.FollowUpState = dive;
        dive.FollowUpState = thrust;
        return new MonsterMoveStateMachine([thrust, dive], thrust);
    }
}
