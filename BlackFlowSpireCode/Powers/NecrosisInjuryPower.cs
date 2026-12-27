using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class NecrosisInjuryPower : BlackFlowSpireElementalInjuryPower
{
    public override string CustomIconPath => ModelDb.Power<SlowPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SlowPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.NECROSIS_INJURY.title");
    public override LocString Description => EnemyMeter
        ? EnemyProgress("POWERS.NECROSIS.enemy") : ModLocalization.CreateLocString("POWERS.NECROSIS_INJURY.description");

    protected override int Threshold(Creature target) =>
        target.Side == MegaCrit.Sts2.Core.Combat.CombatSide.Enemy ? base.Threshold(target) : 3;

    protected override async Task StartBurst(PlayerChoiceContext context, Creature? applier, CardModel? card)
    {
        var burst = ElementalInjuryRules.Necrosis(EnemyMeter);
        await PowerCmd.Apply<NecrosisBurstPower>(context, Owner, burst.Turns, applier, card);
        if (burst.Weak > 0 && Owner.IsAlive && Owner.HasPower<NecrosisBurstPower>())
            await PowerCmd.Apply<WeakPower>(context, Owner, burst.Weak, applier, card);
    }
}

[RegisterPower]
public sealed class NecrosisBurstPower : BlackFlowSpireElementalBurstPower
{
    internal override InjuryKind Injury => InjuryKind.Necrosis;
    public override string CustomIconPath => ModelDb.Power<SlowPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SlowPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.NECROSIS_BURST.title");
    public override LocString Description => EnemyBurst
        ? ModLocalization.CreateLocString("POWERS.NECROSIS_BURST.enemy") : ModLocalization.CreateLocString("POWERS.NECROSIS_BURST.description");

    private bool _spent;

    protected override Task TickBurst(PlayerChoiceContext context)
    {
        var damage = ElementalInjuryRules.Necrosis(EnemyBurst).TickDamage;
        if (damage == 0) return Task.CompletedTask;
        Flash();
        return CreatureCmd.Damage(context, Owner, damage, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
    }

    public override async Task AfterEnergyReset(Player player)
    {
        if (_spent || player.Creature != Owner || player.PlayerCombatState is not { } state) return;
        _spent = true;
        if (state.Energy > 0) await PlayerCmd.LoseEnergy(1, player);
    }
}
