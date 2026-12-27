using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class WitheredDevourer : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1271_nhkodo";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WITHERED_DEVOURER.name");
    public override int MinInitialHp => 60;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected virtual int Armor => 16;
    protected virtual int Damage => 14;
    protected virtual PileType ReturnPile => PileType.Hand;
    private Dictionary<Player, (int Round, CardModel[] Cards)>? _flushed;

    // The normal end-turn discard happens before monsters act. Only include cards still in that pile.
    public override Task AfterFlush(PlayerChoiceContext choiceContext, Player player,
        IReadOnlyCollection<CardModel> flushedCards, IReadOnlyCollection<CardModel> retainedCards)
    {
        if (ReturnPile == PileType.Hand && NextMove?.Id == "SWALLOW_MOVE")
            (_flushed ??= new())[player] = (CombatState.RoundNumber, flushedCards.ToArray());
        return Task.CompletedTask;
    }

    protected virtual IEnumerable<CardModel> Candidates(Player player)
    {
        var state = player.PlayerCombatState!;
        IEnumerable<CardModel> cards = state.Hand.Cards;
        if (_flushed != null && _flushed.TryGetValue(player, out var end) && end.Round == CombatState.RoundNumber)
            cards = cards.Concat(end.Cards.Where(c => c.Pile == state.DiscardPile));
        return cards.OrderByDescending(c => c.EnergyCost.CostsX ? state.Energy : c.EnergyCost.GetResolved()).Take(1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var swallow = new MoveState("SWALLOW_MOVE", async _ =>
        {
            await CreatureCmd.TriggerAnim(Creature, "Attack_A", 25f / 30f);
            var choices = CombatState.PlayerCreatures.Where(c => c.IsAlive && c.Player?.PlayerCombatState != null)
                .OrderBy(c => c.CombatId).Select(c => Candidates(c.Player!).ToArray()).Where(cards => cards.Length > 0).ToArray();
            _flushed = null;
            if (choices.Length > 0)
                await SwallowedCardsPower.Take(this, RunRng.CombatCardSelection.NextItem(choices)!, ReturnPile);
            if (Creature.IsAlive) await CreatureCmd.GainBlock(Creature, Armor, ValueProp.Unpowered, null);
        }, new DebuffIntent(), new DefendIntent());
        var bite = SingleTargetAttack("BITE_MOVE", () => Damage, presentation: a =>
            a.WithAttackerAnim(Creature.GetPower<SwallowedCardsPower>() == null ? "Attack_A2" : "Attack", 25f / 30f));
        var digest = new MoveState("DIGEST_MOVE", async _ =>
        {
            if (Creature.GetPower<SwallowedCardsPower>() is { } meal) await PowerCmd.Remove(meal);
        }, new SleepIntent());
        swallow.FollowUpState = bite;
        bite.FollowUpState = digest;
        digest.FollowUpState = swallow;
        return new MonsterMoveStateMachine([swallow, bite, digest], swallow);
    }
}
