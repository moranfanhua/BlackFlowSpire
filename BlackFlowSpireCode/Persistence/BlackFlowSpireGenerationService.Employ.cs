using System.Text.Json;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    public static IReadOnlyList<BlackFlowSpireEmployedCard> GetEmployedCards(RunState state, ulong playerId) =>
        BlackFlowSpireRunStore.Get(state).EmployedCards.GetValueOrDefault(playerId)?.Cards.ToArray() ?? [];

    public static BlackFlowSpireEmployedCard AddEmployedCard(RunState state, ulong playerId, CardModel card) =>
        AddEmployedCard(state, playerId, CaptureCard(card));

    public static int RemoveEmployedCards(RunState state, ulong playerId, IReadOnlyCollection<long> cardIds)
    {
        if (cardIds.Count == 0) return 0;
        var removed = 0;
        BlackFlowSpireRunStore.Modify(state, data =>
            removed = data.EmployedCards.GetValueOrDefault(playerId)?.Remove(cardIds) ?? 0);
        return removed;
    }

    internal static JsonElement CaptureCard(CardModel card) =>
        JsonSerializer.SerializeToElement(card.ToSerializable(), JsonSerializationUtility.Options);

    internal static BlackFlowSpireEmployedCard AddEmployedCard(RunState state, ulong playerId, JsonElement card)
    {
        BlackFlowSpireEmployedCard entry = null!;
        BlackFlowSpireRunStore.Modify(state, data => entry = AddEmployedCard(data, playerId, card));
        return entry;
    }

    private static BlackFlowSpireEmployedCard AddEmployedCard(BlackFlowSpireRunData data, ulong playerId, JsonElement card)
    {
        if (!data.EmployedCards.TryGetValue(playerId, out var inventory))
            data.EmployedCards.Add(playerId, inventory = new());
        return inventory.Add(card);
    }
}
