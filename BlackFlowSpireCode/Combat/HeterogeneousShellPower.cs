using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Combat;

[RegisterPower]
public sealed class HeterogeneousShellPower : ModPowerTemplate
{
    private int _lastRoll = -1;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => "res://BlackFlowSpire/Images/Collectibles/rogue_6_relic_fight_12.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("POWERS.HETEROGENEOUS_SHELL.title");
    public override LocString Description => BlackFlowSpireLocalization.CreateLocString("POWERS.HETEROGENEOUS_SHELL.description");

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredAttack() ? 0.5m : 1m;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !Owner.IsHittable || _lastRoll == combatState.RoundNumber) return;
        _lastRoll = combatState.RoundNumber;
        var rng = combatState.RunState.Rng.CombatTargets;
        if (rng.NextInt(100) >= 20) return;
        var victim = rng.NextItem(participants.Where(c => c.Player != null && c.IsAlive).OrderBy(c => c.CombatId));
        if (victim != null)
            await PowerCmd.Apply<TauntedPower>(choiceContext, victim, 1, Owner, null);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (!Owner.IsAlive || command.Attacker is not { IsAlive: true } attacker || attacker.Side == Owner.Side ||
            !command.Results.SelectMany(hit => hit).Any(result => result.Receiver == Owner)) return;
        Flash();
        HeterogeneousSlug.PlayEffect(attacker, "Counter");
        // One blockable damage event per attack command, never another attack command.
        await CreatureCmd.Damage(choiceContext, attacker, 2, ValueProp.Unpowered, Owner, null, null);
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.CombatState is not { } combat) return;
        var taunts = combat.PlayerCreatures.SelectMany(player => player.GetPowerInstances<TauntedPower>());
        foreach (var taunt in taunts.Where(power => power.Applier == oldOwner).ToArray())
            await PowerCmd.Remove(taunt);
    }
}
