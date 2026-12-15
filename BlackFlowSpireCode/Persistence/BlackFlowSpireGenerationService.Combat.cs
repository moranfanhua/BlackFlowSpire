using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    public static BlackFlowSpireDamageMultipliers GetDamageMultipliers(RunState state) => BlackFlowSpireRunStore.Get(state).DamageMultipliers;

    public static void SetDamageMultipliers(RunState state, BlackFlowSpireDamageMultipliers multipliers, bool replicated = false)
    {
        if (!IsEnabled(state) || (!replicated && BlackFlowSpireTeam.IsGuest)) return;
        // Team snapshots apply between battles. A change during an online battle
        // must come from a deterministic effect executed on all peers.
        if (!replicated && BlackFlowSpireTeam.IsOnline && CombatManager.Instance.IsInProgress)
            throw new InvalidOperationException("Changes to damage multipliers during an online battle must be replicated.");
        RestoreDamageMultipliers(state, multipliers);
        if (!replicated) BlackFlowSpireTeam.Publish(state);
    }

    internal static void RestoreDamageMultipliers(RunState state, BlackFlowSpireDamageMultipliers multipliers)
    {
        ArgumentNullException.ThrowIfNull(multipliers);
        BlackFlowSpireRunStore.Modify(state, data => data.DamageMultipliers = multipliers);
    }

    public static decimal GetPlayerLifeMultiplier(RunState state, ulong playerId) =>
        BlackFlowSpireRunStore.Get(state).PlayerLifeMultipliers.GetValueOrDefault(playerId, 1m);

    public static void SetPlayerLifeMultiplier(RunState state, ulong playerId, decimal multiplier)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(multiplier);
        if (!IsEnabled(state) || BlackFlowSpireTeam.IsGuest) return;
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            if (multiplier == 1m) data.PlayerLifeMultipliers.Remove(playerId);
            else data.PlayerLifeMultipliers[playerId] = multiplier;
        });
        BlackFlowSpireTeam.Publish(state);
    }

    internal static (int Current, int Maximum, int Shield) GetTargetLife(RunState state)
    {
        var data = BlackFlowSpireRunStore.Get(state);
        return (data.TargetLife, data.MaxTargetLife, data.TargetShield);
    }

    public static void GrantTargetLife(RunState state, int maxLifeGain = 0, int lifeRestored = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLifeGain);
        ArgumentOutOfRangeException.ThrowIfNegative(lifeRestored);
        if (!IsEnabled(state) || BlackFlowSpireTeam.IsGuest) return;

        BlackFlowSpireRunStore.Modify(state, data => IncreaseTargetLife(data, maxLifeGain, lifeRestored));
        BlackFlowSpireTeam.Publish(state);
    }

    private static void IncreaseTargetLife(BlackFlowSpireRunData data, int maxLifeGain, int lifeRestored)
    {
        data.MaxTargetLife = checked(data.MaxTargetLife + maxLifeGain);
        data.TargetLife = (int)Math.Min(data.MaxTargetLife, (long)data.TargetLife + lifeRestored);
    }

    // A replicated movement reward already runs once on every peer before combat starts.
    public static void GrantTargetShield(RunState state, int amount, bool replicated = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0 || !IsEnabled(state) || (!replicated && BlackFlowSpireTeam.IsGuest)) return;
        BlackFlowSpireRunStore.Modify(state, data => data.TargetShield = checked(data.TargetShield + amount));
        if (!replicated) BlackFlowSpireTeam.Publish(state);
    }

    internal static int SettleCombatHealth(RunState state, BlackFlowSpireCombatHealth health, long teamMaxHp) =>
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            var loveGrassCount = data.Engine.NaturalParts.Count(part => part.Kind == BlackFlowSpireNaturalPartKind.LoveGrass);
            var (lifeLost, shieldUsed) = health.GetLosses(teamMaxHp, data.TargetLife, data.TargetShield, loveGrassCount);
            BlackFlowSpireNaturalRules.CombatFinished(data.Engine, targetLifeLost: lifeLost);
            data.TargetLife -= lifeLost;
            data.TargetShield -= shieldUsed;
        }).TargetLife;

    internal static void RecordSpecialVictory(RunState state, BlackFlowSpireSpecialEncounter kind)
    {
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            if (kind == BlackFlowSpireSpecialEncounter.Hunt
                && (!data.Progress.TryGetValue(state.CurrentActIndex, out var progress) || !BlackFlowSpireHuntRules.WinBattle(progress))) return;
            var collectibles = data.Engine.Collectibles;
            collectibles.SpecialVictoryAttackSpeed = checked(collectibles.SpecialVictoryAttackSpeed
                + BlackFlowSpireCollectibleRules.SpecialVictoryAttackSpeed(collectibles, kind));
        });
    }
}
