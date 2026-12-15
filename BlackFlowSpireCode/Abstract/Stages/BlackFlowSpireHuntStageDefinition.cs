using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Abstract.Stages;

// Hunt rewards and progression are selected by SpecialEncounter.Hunt.
// The underlying monster room has only one version.
public abstract class BlackFlowSpireHuntStageDefinition : BlackFlowSpireStageDefinition
{
    internal static void ValidateSetup(Map.Models.BlackFlowSpireCombatSetup setup)
    {
        if (setup.Special != Map.Models.BlackFlowSpireSpecialEncounter.Hunt
            || setup.Stage is not { Variant: BlackFlowSpireBattleVariant.Normal } stage
            || setup.EncounterId != stage.SourceEncounterId || setup.Enemies is not { Count: > 0 }
            || BlackFlowSpireStageCatalog.Find(stage.StageId) is not BlackFlowSpireHuntStageDefinition definition
            || definition.Hunt.Id != stage.VersionId || definition.Hunt.SourceEncounterId != stage.SourceEncounterId)
            throw new InvalidDataException("Invalid hunt encounter.");
        stage.Validate();
        definition.Hunt.ValidateFormation(setup.Enemies);
    }

    public abstract BlackFlowSpireStageVersionDefinition Hunt { get; }

    public sealed override BlackFlowSpireStageVersionDefinition GetVersion(BlackFlowSpireBattleVariant variant) =>
        variant == BlackFlowSpireBattleVariant.Normal ? Hunt
            : throw new ArgumentException("A hunt has no emergency or boss version.", nameof(variant));
}
