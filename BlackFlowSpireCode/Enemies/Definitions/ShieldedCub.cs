using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Cards;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.BattleEnvironments.Definitions;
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

[RegisterMonster]
public sealed class ShieldedCub : ElusivePrize
{
    public override string SourceEnemyId => "enemy_2085_skzjxd";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SHIELDED_CUB.name");
    public override int MinInitialHp => 44;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override bool MimicInitialHp => true;

    // Each combatant owns its card history, including the disguised plant.
    internal sealed class Guard
    {
        private readonly Dictionary<Creature, CardPlay> _first = new();

        internal decimal Multiplier(Creature? dealer, CardModel? card, CardPlay? play) =>
            dealer is { IsPlayer: true } && card?.Type == CardType.Attack &&
            (!_first.TryGetValue(dealer, out var first) || first == play) ? 0.2m : 1m;

        internal void Record(Creature owner, AttackCommand command)
        {
            if (command.Attacker is { IsPlayer: true } player && command.CardPlay?.Card.Type == CardType.Attack &&
                command.Results.SelectMany(hit => hit).Any(hit => hit.Receiver == owner))
                _first.TryAdd(player, command.CardPlay);
        }

        internal void Reset() => _first.Clear();
    }

    private readonly Guard _guard = new();

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Creature ? _guard.Multiplier(dealer, cardSource, cardPlay) : 1m;

    public override Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        _guard.Record(Creature, command);
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combat)
    {
        if (side == CombatSide.Player) _guard.Reset();
        return Task.CompletedTask;
    }

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var guard = new MoveState("GUARD_MOVE", _ => Task.CompletedTask, new BuffIntent());
        var slap = actor.SingleTargetAttack("SLAP_MOVE", () => 8, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var leave = Leave(actor);
        guard.FollowUpState = slap;
        slap.FollowUpState = leave;
        leave.FollowUpState = guard;
        return new MonsterMoveStateMachine([guard, slap, leave], guard);
    }
}
