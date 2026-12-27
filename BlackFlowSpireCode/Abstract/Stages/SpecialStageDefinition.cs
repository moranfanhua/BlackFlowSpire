using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Abstract.Stages;

public enum SpecialStageKind { Stronghold, Roamer, Incident }

public abstract class SpecialStageDefinition : BlackFlowSpireStageDefinition
{
    public sealed override string Region => "RO6_SPECIAL";
    public abstract SpecialStageKind Kind { get; }
    public abstract BlackFlowSpireStageVersionDefinition Normal { get; }
    public virtual BlackFlowSpireStageVersionDefinition? Emergency => null;
    public sealed override BlackFlowSpireStageVersionDefinition GetVersion(BlackFlowSpireBattleVariant variant) =>
        variant switch
        {
            BlackFlowSpireBattleVariant.Normal => Normal,
            BlackFlowSpireBattleVariant.Emergency when Emergency != null => Emergency,
            _ => throw new ArgumentException($"Unsupported variant for {Id}.", nameof(variant))
        };

    internal static BlackFlowSpireStageAssignment Pick(BlackFlowSpireMap map, SpecialStageKind kind, string salt)
    {
        var random = new StableRandom(map.Seed, map.ActIndex, salt);
        var pool = BlackFlowSpireStageCatalog.Definitions.OfType<SpecialStageDefinition>()
            .Where(d => d.Kind == kind).OrderBy(d => d.Id, StringComparer.Ordinal).ToArray();
        var snapshot = pool[random.Next(pool.Length)].CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        var seed = ((ulong)(uint)random.Next(int.MaxValue) << 32) | (uint)random.Next(int.MaxValue);
        return new(snapshot.SourceEncounterId, seed, snapshot);
    }

    internal static void ValidateResident(BlackFlowSpireCombatSetup setup, SpecialStageKind? kind = null)
    {
        if (setup.Special != BlackFlowSpireSpecialEncounter.Resident ||
            setup.Stage is not { Variant: BlackFlowSpireBattleVariant.Normal } stage ||
            BlackFlowSpireStageCatalog.Find(stage.StageId) is not SpecialStageDefinition definition ||
            definition.Kind == SpecialStageKind.Incident || kind != null && definition.Kind != kind ||
            definition.Normal.Id != stage.VersionId || stage.SourceEncounterId != setup.EncounterId ||
            setup.EncounterId != definition.Normal.SourceEncounterId || setup.Enemies == null ||
            !definition.Normal.BuildFormation([], setup.Seed).SequenceEqual(setup.Enemies))
            throw new InvalidDataException("Invalid resident combat setup.");
        stage.Validate();
    }
}
