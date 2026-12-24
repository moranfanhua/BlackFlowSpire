using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class FirebrandPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<FlameBarrierPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<FlameBarrierPower>().ResolvedBigIconPath;
    private bool Increasing => IsMutable && Owner?.Monster is Elbert { IncreasingFirebrand: true };
    public override LocString Title => ModLocalization.CreateLocString(Increasing ? "POWERS.GROWING_FIREBRAND.title" : "POWERS.FIREBRAND.title");
    public override LocString Description => ModLocalization.CreateLocString(Increasing ? "POWERS.GROWING_FIREBRAND.description" : "POWERS.FIREBRAND.description");

    private uint? _target;
    private int _sequence;
    private int _skills;
    private FirebrandVisuals? _visual;
    private Creature? Victim => Owner.CombatState?.GetCreature(_target) is { IsHittable: true } target ? target : null;
    public override int DisplayAmount => _target.HasValue ? FirebrandRules.Damage(_skills, Increasing) : 0;

    internal async Task Advance()
    {
        var context = new ThrowingPlayerChoiceContext();
        if (Victim is { } victim)
        {
            _visual?.Explode();
            _visual = null;
            var results = await CreatureCmd.Damage(context, victim, DisplayAmount, ValueProp.Unpowered, Owner, null, null);
            if (victim.IsAlive && results.Any(r => r.Receiver == victim && r.UnblockedDamage > 0))
                await BlackFlowSpireElementalInjuryPower.Inflict<NecrosisInjuryPower>(context, victim, 1, Owner);
        }
        Cancel();
        if (!Owner.IsAlive || Owner.CombatState is not { } combat || Owner.CombatId is not uint id) return;
        var random = TargetedAttack.TargetRandom(combat, id, "FIREBRAND", _sequence++);
        _target = EnemyTargeting.Select(combat.PlayerCreatures.Where(c => c.IsHittable && c.CombatId.HasValue)
            .Select(c => (c.CombatId!.Value, c.CurrentHp)), BlackFlowSpireEnemyTargetRule.RandomPlayer, random);
        _skills = 0;
        if (Victim is { } target) _visual = FirebrandVisuals.Create(Owner, target, DisplayAmount);
        InvokeDisplayAmountChanged();
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!cardPlay.IsFirstInSeries || cardPlay.Card.Type != CardType.Skill || cardPlay.Player.Creature != Victim ||
            _skills >= FirebrandRules.MaxSteps) return Task.CompletedTask;
        _skills++;
        _visual?.Move(_skills, DisplayAmount);
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    internal void Cancel()
    {
        _target = null;
        InvokeDisplayAmountChanged();
        _visual?.Dismiss();
        _visual = null;
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (!wasRemovalPrevented && (creature == Owner || creature.CombatId == _target)) Cancel();
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        Cancel();
        return Task.CompletedTask;
    }
}
