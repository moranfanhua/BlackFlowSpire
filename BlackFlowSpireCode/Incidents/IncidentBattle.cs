using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Incidents;

internal static class IncidentBattle
{
    private static readonly string[] BlackBirthStages =
        ["BLACK_BIRTH_REVELRY", "BLACK_BIRTH_WRATH", "BLACK_BIRTH_EXTINCTION", "BLACK_BIRTH_CRYSTAL_SWARM"];

    internal static BlackFlowSpireStageAssignment Select(BlackFlowSpireMap map, IncidentChoice choice, StableRandom random)
    {
        var stage = choice.Battle switch
        {
            "NEXT_FLOOR" => NextFloor(map, random),
            "BLACK_BIRTH" => BlackFlowSpireStageCatalog.Get(BlackBirthStages[random.Next(BlackBirthStages.Length)]),
            null => throw new InvalidOperationException("Missing incident stage."),
            _ => BlackFlowSpireStageCatalog.Get(choice.Battle)
        };
        if (choice.Battle != "NEXT_FLOOR" && stage is not SpecialStageDefinition { Kind: SpecialStageKind.Incident })
            throw new InvalidDataException("Invalid incident stage.");
        var variant = choice.Emergency ? BlackFlowSpireBattleVariant.Emergency : BlackFlowSpireBattleVariant.Normal;
        var snapshot = stage.CreateSnapshot(variant);
        var seed = ((ulong)(uint)random.Next(int.MaxValue) << 32) | (uint)random.Next(int.MaxValue);
        return new(snapshot.SourceEncounterId, seed, snapshot);
    }

    private static BlackFlowSpireStageDefinition NextFloor(BlackFlowSpireMap map, StableRandom random)
    {
        var pool = BlackFlowSpireStageCatalog.ForRegion($"RO6_{map.ActIndex + 2}");
        if (pool.Count == 0) throw new InvalidOperationException("No following floor to draw from.");
        return pool[random.Next(pool.Count)];
    }

    // The event becomes a pending fight in place. Do not move residents, pay AP,
    // advance the step counter or notify completion until the room is cleared.
    internal static BlackFlowSpireMoveResult Prepare(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireIncidentProgress incident, IncidentChoice choice, BlackFlowSpireCombatSetup setup)
    {
        var node = map.GetNode(map.PositionNodeId);
        if (!BlackFlowSpireIncidentRules.IsPending(map, progress) || setup.Stage is not { } stage ||
            choice.Battle == null || choice.NextStages.Length != 0 || setup.Special != BlackFlowSpireSpecialEncounter.None)
            throw new InvalidDataException("Invalid incident battle transition.");
        setup.Incident = incident with { SelectedChoices = [.. incident.SelectedChoices, choice.Id] };
        node.Kind = BlackFlowSpireNodeKind.Combat;
        node.Content = choice.Emergency ? BlackFlowSpireNodeContent.EliteCombat : BlackFlowSpireNodeContent.NormalCombat;
        node.CombatSetup = setup;
        node.Details = stage.CreateDetails();
        node.CanPassThrough = false;
        progress.IncidentProgress = null;
        return new(node.Id, true, progress.ActionPointsRemaining);
    }
}
