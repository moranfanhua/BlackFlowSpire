using BlackFlowSpire.Ui.Common;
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
        ? EnemyProgress() : ModLocalization.CreateLocString("POWERS.NECROSIS_INJURY.description");

    protected override int Threshold(Creature target) =>
        target.Side == MegaCrit.Sts2.Core.Combat.CombatSide.Enemy ? base.Threshold(target) : 3;
    protected override Task StartBurst(PlayerChoiceContext context, Creature? applier, CardModel? card) =>
        PowerCmd.Apply<NecrosisBurstPower>(context, Owner, 1, applier, card);
}

[RegisterPower]
public sealed class NecrosisBurstPower : BlackFlowSpireElementalBurstPower
{
    public override string CustomIconPath => ModelDb.Power<SlowPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SlowPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.NECROSIS_BURST.title");
    public override LocString Description => EnemyBurst
        ? ModLocalization.CreateLocString("POWERS.BURST.enemy") : ModLocalization.CreateLocString("POWERS.NECROSIS_BURST.description");

    private bool _spent;

    public override async Task AfterEnergyReset(Player player)
    {
        if (_spent || player.Creature != Owner || player.PlayerCombatState is not { } state) return;
        _spent = true;
        if (state.Energy > 0) await PlayerCmd.LoseEnergy(1, player);
    }
}
