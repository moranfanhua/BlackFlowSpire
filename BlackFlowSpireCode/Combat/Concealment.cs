using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies.Definitions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace BlackFlowSpire.Combat;

internal static class Concealment
{
    // Do not ask ShouldAllowTargeting here: two concealed units can ask about each other.
    internal static bool HasCover(ICombatState combat) => combat.Enemies.Any(c =>
        c.IsAlive && !HollowPlant.IsCivilian(c) && c.Monster is not
            (BlackFlowSpireEnemyModel { RetreatWhenAlone: true } or HiddenPerformer { Concealed: true }
            or ShadowCleaner { Concealed: true } or WeepingThief { Concealed: true }
            or BlightedFang { Concealed: true } or HollowPlant { Concealed: true }));

    internal static Creature? FirstPerformer(ICombatState combat) => combat.Enemies
        .Where(c => c.IsAlive && c.Monster is HiddenPerformer { Concealed: true }).MinBy(c => c.CombatId);
}
