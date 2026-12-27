using BlackFlowSpire.Parts;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class DestructionTacticsSquad() : BlackFlowSpireSquadBehavior(11)
{
    public override BlackFlowSpireShopOfferKind? Specialty => BlackFlowSpireShopOfferKind.ColorlessPack;

    public override bool CanConvertBattleTicket => true;

    public override bool ConvertToColorless(BlackFlowSpireMap map, string battle, ulong player) =>
        new StableRandom(map.Seed, map.ActIndex, FormattableString.Invariant($"squads/11/colorless/v1/{battle}/{player}"))
            .Next(3) == 0;
}
