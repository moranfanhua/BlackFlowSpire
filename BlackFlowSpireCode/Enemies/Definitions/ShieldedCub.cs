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

    private readonly Dictionary<Creature, CardPlay?> _guarded = new();

    private bool Guards(Creature? target, Creature? dealer, CardModel? card, CardPlay? play) =>
        target == Creature && dealer is { IsPlayer: true } && card?.Type == CardType.Attack &&
        (!_guarded.TryGetValue(dealer, out var first) || first == play && first != null);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        Guards(target, dealer, cardSource, cardPlay) ? 0.2m : 1m;

    public override Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker is { IsPlayer: true } player && command.CardPlay?.Card.Type == CardType.Attack &&
            command.Results.SelectMany(hit => hit).Any(hit => hit.Receiver == Creature))
            _guarded.TryAdd(player, command.CardPlay);
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combat)
    {
        if (side == CombatSide.Player) _guarded.Clear();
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
