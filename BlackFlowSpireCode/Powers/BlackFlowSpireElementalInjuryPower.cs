using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

/// <summary>Each element accumulates independently until one breaks the shared elemental gauge.</summary>
public abstract class BlackFlowSpireElementalInjuryPower : ModPowerTemplate
{
    public sealed override PowerType Type => PowerType.Debuff;
    public sealed override PowerStackType StackType => PowerStackType.Counter;

    protected static bool IsBossTarget(Creature target) =>
        ElementalInjuryRules.IsBossTarget((target.Monster as BlackFlowSpireEnemyModel)?.Rank,
            target.IsPrimaryEnemy && target.CombatState?.Encounter?.RoomType == RoomType.Boss);

    protected virtual int Threshold(Creature target) => ElementalInjuryRules.Threshold(IsBossTarget(target));

    protected bool EnemyMeter => IsMutable && Owner?.Side == CombatSide.Enemy;

    protected LocString EnemyProgress(string key)
    {
        var text = ModLocalization.CreateLocString(key);
        text.Add("Threshold", Threshold(Owner));
        return text;
    }

    /// <summary>Use this entry point for hits so a locked gauge never consumes Artifact.</summary>
    public static async Task Inflict<T>(PlayerChoiceContext context, Creature target, int amount,
        Creature? applier = null, CardModel? card = null) where T : BlackFlowSpireElementalInjuryPower
    {
        if (amount <= 0 || !target.CanReceivePowers || target.GetPower<BlackFlowSpireElementalBurstPower>() != null)
            return;

        await PowerCmd.Apply<T>(context, target, amount, applier, card);
    }

    // PowerCmd calls this for both the initial application and subsequent stack changes.
    public sealed override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power != this || amount <= 0 || Amount < Threshold(Owner) || !Owner.IsAlive ||
            Owner.GetPower<BlackFlowSpireElementalBurstPower>() != null) return;

        var target = Owner;
        await StartBurst(choiceContext, applier, cardSource);

        // Only the threshold-crossing hit can grant bonus damage, never a later burst tick.
        if (!target.IsAlive || target.GetPower<BlackFlowSpireElementalBurstPower>() is not { } burst
            || target.CombatState?.RunState is not RunState run || RunStore.GetEnabled(run) is not { } data) return;
        var bonus = BlackFlowSpireCollectibleRules.BurstDamage(data.Engine.Collectibles, burst.Injury,
            applier?.Side == CombatSide.Player, target.Side == CombatSide.Enemy);
        if (bonus > 0)
            await CreatureCmd.Damage(choiceContext, target, bonus, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
    }

    protected abstract Task StartBurst(PlayerChoiceContext context, Creature? applier, CardModel? card);
}

/// <summary>Amount is remaining owner turns. The burst itself holds the shared recovery lock.</summary>
public abstract class BlackFlowSpireElementalBurstPower : ModPowerTemplate
{
    internal abstract InjuryKind Injury { get; }
    protected bool EnemyBurst => IsMutable && Owner?.Side == CombatSide.Enemy;

    // Artifact has already checked the incoming injury. The break is not a second debuff application.
    public sealed override PowerType Type => PowerType.Buff;
    public sealed override PowerStackType StackType => PowerStackType.Counter;

    public sealed override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        // The shared lock is installed. Clear every meter before any burst damage or other effects.
        foreach (var meter in Owner.Powers.OfType<BlackFlowSpireElementalInjuryPower>().ToArray())
            await PowerCmd.Remove(meter);
        await OnBurstStarted();
    }

    protected virtual Task OnBurstStarted() => Task.CompletedTask;

    public sealed override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target,
        decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        bool blocked = target == Owner && amount > 0 &&
            canonicalPower is BlackFlowSpireElementalInjuryPower or BlackFlowSpireElementalBurstPower;
        modifiedAmount = blocked ? 0 : amount;
        return blocked;
    }

    public sealed override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != Owner.Side || !Owner.IsAlive || !participants.Contains(Owner)) return;
        await TickBurst(choiceContext);
        if (Owner.IsAlive && Owner.Powers.Contains(this)) await PowerCmd.Decrement(this);
    }

    protected virtual Task TickBurst(PlayerChoiceContext context) => Task.CompletedTask;
}
