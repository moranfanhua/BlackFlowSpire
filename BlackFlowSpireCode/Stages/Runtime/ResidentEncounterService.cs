using BlackFlowSpire.Abstract.Stages;
using MegaCrit.Sts2.Core.Runs;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Monsters;

namespace BlackFlowSpire.Stages.Runtime;

internal static class ResidentEncounterService
{
    public static void Populate(IRunState state, BlackFlowSpireMap map)
    {
        foreach (var node in map.Nodes.Where(node => node.Content == BlackFlowSpireNodeContent.BattleSavage))
            node.CombatSetup ??= Build(state, map, SpecialStageKind.Stronghold, $"resident-combat/v1/stronghold/{node.Id}");
        foreach (var resident in map.RoamingResidents)
            resident.CombatSetup = CreateHoppers(map, $"resident-combat/v1/roamer/{resident.Id}", BlackFlowSpireSpecialEncounter.Resident, 1);
    }

    private static BlackFlowSpireCombatSetup Build(IRunState state, BlackFlowSpireMap map, SpecialStageKind kind, string salt)
    {
        var assignment = SpecialStageDefinition.Pick(map, kind, salt);
        var setup = EncounterFactory.CreateSetup(state, assignment.Stage, assignment.Seed);
        setup.Special = BlackFlowSpireSpecialEncounter.Resident;
        return setup;
    }

    internal static BlackFlowSpireCombatSetup CreateHunt(BlackFlowSpireMap map) =>
        map.HuntSetup ?? CreateHoppers(map, "hunt-combat/v1", BlackFlowSpireSpecialEncounter.Hunt, 2);

    private static BlackFlowSpireCombatSetup CreateHoppers(BlackFlowSpireMap map, string salt, BlackFlowSpireSpecialEncounter special, int count)
    {
        var random = new StableRandom(map.Seed, map.ActIndex, salt);
        var seed = ((ulong)(uint)random.Next(int.MaxValue) << 32) | (uint)random.Next(int.MaxValue);
        var enemy = new BlackFlowSpireEnemySlot(ModelDb.Monster<ThievingHopper>().Id.ToString(), null);
        return new()
        {
            EncounterId = ModelDb.Encounter<ThievingHopperWeak>().Id.ToString(),
            Seed = seed, Enemies = Enumerable.Repeat(enemy, count).ToList(), Special = special
        };
    }
}
