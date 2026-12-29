using BlackFlowSpire.Abstract.Stages;
using MegaCrit.Sts2.Core.Runs;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Runtime;

internal static class ResidentEncounterService
{
    public static void Populate(IRunState state, BlackFlowSpireMap map)
    {
        foreach (var node in map.Nodes.Where(node => node.Content == BlackFlowSpireNodeContent.BattleSavage))
            node.CombatSetup ??= Build(state, map, SpecialStageKind.Stronghold, $"resident-combat/v1/stronghold/{node.Id}");
        foreach (var resident in map.RoamingResidents)
            resident.CombatSetup ??= Build(state, map, SpecialStageKind.Roamer, $"resident-combat/v1/roamer/{resident.Id}");
    }

    private static BlackFlowSpireCombatSetup Build(IRunState state, BlackFlowSpireMap map, SpecialStageKind kind, string salt)
    {
        var assignment = SpecialStageDefinition.Pick(map, kind, salt);
        var setup = EncounterFactory.CreateSetup(state, assignment.Stage, assignment.Seed);
        setup.Special = BlackFlowSpireSpecialEncounter.Resident;
        return setup;
    }

    internal static BlackFlowSpireCombatSetup CreateHunt(BlackFlowSpireMap map) =>
        map.HuntSetup ?? throw new InvalidDataException("Missing forest hunt setup.");
}
