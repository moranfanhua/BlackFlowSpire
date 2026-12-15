using BlackFlowSpire.Combat;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

/// <summary>Each element accumulates independently until one breaks the shared elemental gauge.</summary>
public abstract class BlackFlowSpireElementalInjuryPower : ModPowerTemplate
{
    public sealed override PowerType Type => PowerType.Debuff;
    public sealed override PowerStackType StackType => PowerStackType.Counter;

    protected virtual int Threshold(Creature target) => ElementalInjuryRules.Threshold(
        target.IsPrimaryEnemy && target.CombatState?.Encounter?.RoomType == RoomType.Boss);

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

        // Install the shared lock before removal hooks can inflict another element.
        await StartBurst(choiceContext, applier, cardSource);
        if (Owner.GetPower<BlackFlowSpireElementalBurstPower>() == null) return;
        foreach (var meter in Owner.Powers.OfType<BlackFlowSpireElementalInjuryPower>().ToArray())
            await PowerCmd.Remove(meter);
    }

    protected abstract Task StartBurst(PlayerChoiceContext context, Creature? applier, CardModel? card);
}

/// <summary>Amount is remaining owner turns. The burst itself holds the shared recovery lock.</summary>
public abstract class BlackFlowSpireElementalBurstPower : ModPowerTemplate
{
    // Artifact has already checked the incoming injury. The break is not a second debuff application.
    public sealed override PowerType Type => PowerType.Buff;
    public sealed override PowerStackType StackType => PowerStackType.Counter;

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
