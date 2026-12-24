using System.Runtime.CompilerServices;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class FrozenPower : SkipTurnPower
{
    public override LocString Title => ModLocalization.CreateLocString("POWERS.FROZEN.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.FROZEN.description");

    // RoundNumber advances only after the enemy turn. Keep the vulnerability without extending the skip.
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<uint, int>> SkippedRounds = new();

    internal static bool IsExposed(Creature target) =>
        target.HasPower<FrozenPower>() ||
        (target.CombatState is { } combat && target.CombatId is uint id &&
         SkippedRounds.TryGetValue(combat, out var rounds) && rounds.TryGetValue(id, out var round) &&
         round == combat.RoundNumber);

    public override Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Skipping && side == CombatSide.Player && participants.Contains(Owner) &&
            Owner.CombatId is uint id && Owner.CombatState is { } combat)
            SkippedRounds.GetOrCreateValue(combat)[id] = combat.RoundNumber;
        return base.AfterSideTurnEndLate(choiceContext, side, participants);
    }

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target,
        decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        bool blocked = target == Owner && amount > 0 && canonicalPower is ColdPower;
        modifiedAmount = blocked ? 0 : amount;
        return blocked;
    }
}
