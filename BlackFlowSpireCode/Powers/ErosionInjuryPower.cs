using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class ErosionInjuryPower : BlackFlowSpireElementalInjuryPower
{
    public override string CustomIconPath => ModelDb.Power<FrailPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<FrailPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SINGING_BOATSWAIN.erosion");
    public override LocString Description => EnemyMeter
        ? EnemyProgress("POWERS.EROSION.enemy") : ModLocalization.CreateLocString("ENEMIES.SINGING_BOATSWAIN.desc");
    protected override int Threshold(Creature target) =>
        target.Side == CombatSide.Enemy ? base.Threshold(target) : 3;

    protected override async Task StartBurst(PlayerChoiceContext context, Creature? applier, CardModel? card)
    {
        var burst = ElementalInjuryRules.Erosion(EnemyMeter, Owner.Block);
        await PowerCmd.Apply<ErosionBurstPower>(context, Owner, burst.Turns, applier, card);
        if (!Owner.IsAlive || !Owner.HasPower<ErosionBurstPower>()) return;
        if (burst.BlockLost > 0) await CreatureCmd.LoseBlock(context, Owner, burst.BlockLost, applier);
        if (!Owner.IsAlive) return;
        if (burst.Vulnerable > 0) await PowerCmd.Apply<VulnerablePower>(context, Owner, burst.Vulnerable, applier, card);
        if (burst.Frail > 0) await PowerCmd.Apply<FrailPower>(context, Owner, burst.Frail, applier, card);
    }
}

[RegisterPower]
public sealed class ErosionBurstPower : BlackFlowSpireElementalBurstPower
{
    internal override InjuryKind Injury => InjuryKind.Erosion;
    public override string CustomIconPath => ModelDb.Power<FrailPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<FrailPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SINGING_BOATSWAIN.burst");
    public override LocString Description => EnemyBurst
        ? ModLocalization.CreateLocString("POWERS.EROSION_BURST.enemy")
        : ModLocalization.CreateLocString("ENEMIES.SINGING_BOATSWAIN.lock");
}
