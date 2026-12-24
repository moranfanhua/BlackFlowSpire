using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class DisplacedPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<WeakPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<WeakPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.DISPLACED.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.DISPLACED.description");

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || player.PlayerCombatState is not { } state) return;
        // CardPileCmd.Draw has completed. Stable ordering breaks ties by position in hand.
        var cards = state.Hand.Cards.OrderBy(c => c.EnergyCost.CostsX ? state.Energy : c.EnergyCost.GetResolved())
            .Take(Amount).ToArray();
        await PowerCmd.Remove(this);
        if (cards.Length > 0) await CardCmd.Discard(choiceContext, cards);
    }
}
