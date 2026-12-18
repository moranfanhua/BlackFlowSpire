using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class HerdRestPower : BlackFlowSpireStandbyPower
{
    protected override string OpeningMoveId => Hornbeast.Ram;
    protected override bool WakeOnHpLoss => false;
    public override string CustomIconPath => ModelDb.Power<AsleepPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<AsleepPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.HERD_REST.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.HERD_REST.description");

    // A blocked or lethal hit still alarms the herd. Damage previews never enter this hook.
    public override async Task BeforeDamageReceived(PlayerChoiceContext choiceContext, Creature target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || !props.IsPoweredAttack() || Owner.CombatState is not { } combat) return;
        foreach (var ally in combat.Enemies.OrderBy(c => c.CombatId).ToArray())
            if (ally.GetPower<HerdRestPower>() is { } rest) await rest.Wake();
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        combatState.RoundNumber >= 4 ? Wake() : Task.CompletedTask;
}
