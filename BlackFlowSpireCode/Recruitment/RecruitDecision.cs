using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using BlackFlowSpire.Persistence;

namespace BlackFlowSpire.Recruitment;

// Index is always in the original ticket or deck, never the sorted/filtered UI list.
internal sealed record RecruitDecision(RecruitSource Source, string SourceId, RecruitAction Action,
    int Index, string CardKey, int ExpectedCost, bool ExpectedDirectUpgrade);

// A null selection returns without consuming anything. Only external rewards can be skipped or stashed.
internal sealed record RecruitSelection(RecruitDecision? Decision = null, bool Stash = false)
{
    internal const int StashIndex = -2;
    internal const int SkipIndex = -1;

    // PlayerChoiceSynchronizer transports integer lists. Include the identity of the
    // exact quoted decision, so filtering or a shifted deck cannot change its meaning.
    internal static List<int> Encode(RecruitSelection? selection)
    {
        if (selection == null) return [];
        if (selection.Stash) return [StashIndex];
        if (selection.Decision is not { } choice) return [SkipIndex];
        var digest = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(choice));
        List<int> values = [(int)choice.Action, choice.Index];
        for (int offset = 0; offset < 16; offset += 4)
            values.Add(BinaryPrimitives.ReadInt32LittleEndian(digest.AsSpan(offset)));
        return values;
    }

    internal static RecruitSelection? Decode(List<int>? values, IEnumerable<RecruitDecision> choices)
    {
        if (values is [StashIndex]) return new(Stash: true);
        if (values is [SkipIndex]) return new();
        if (values is not [var action, var index, _, _, _, _]) return null;
        var match = choices.FirstOrDefault(c => (int)c.Action == action && c.Index == index);
        if (match == null) return null;
        var result = new RecruitSelection(match);
        return values.SequenceEqual(Encode(result)) ? result : null;
    }
}
