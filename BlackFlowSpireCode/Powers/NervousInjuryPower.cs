using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class NervousInjuryPower : BlackFlowSpireElementalInjuryPower
{
    public override string CustomIconPath => ModelDb.Power<AsleepPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<AsleepPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.NERVOUS_INJURY.title");
    public override LocString Description => EnemyMeter
        ? EnemyProgress() : ModLocalization.CreateLocString("POWERS.NERVOUS_INJURY.description");

    protected override int Threshold(Creature target) =>
        target.Side == MegaCrit.Sts2.Core.Combat.CombatSide.Enemy ? base.Threshold(target) : 3;

    protected override async Task StartBurst(PlayerChoiceContext context, Creature? applier, CardModel? card)
    {
        await PowerCmd.Apply<NervousBurstPower>(context, Owner, 1, applier, card);
        if (Owner.Player != null && Owner.HasPower<NervousBurstPower>())
            await CardPileCmd.AddToCombatAndPreview<Dazed>(Owner, PileType.Draw, 1, null, CardPilePosition.Random);
    }
}

[RegisterPower]
public sealed class NervousBurstPower : BlackFlowSpireElementalBurstPower
{
    public override string CustomIconPath => ModelDb.Power<AsleepPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<AsleepPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.NERVOUS_BURST.title");
    public override LocString Description => EnemyBurst
        ? ModLocalization.CreateLocString("POWERS.BURST.enemy") : ModLocalization.CreateLocString("POWERS.NERVOUS_BURST.description");
}
