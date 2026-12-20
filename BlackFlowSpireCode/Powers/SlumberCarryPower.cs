using BlackFlowSpire.Enemies;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class SlumberCarryPower : TransportedAllyPower
{
    protected override string Riding => "SLUMBER_CARRY_MOVE";
    public override string CustomIconPath => ModelDb.Power<AsleepPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<AsleepPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.SLUMBER_CARRY.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.SLUMBER_CARRY.description");

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == Owner.Side ? PowerCmd.Remove(this) : Task.CompletedTask;

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) =>
        !wasRemovalPrevented && creature == Applier ? PowerCmd.Remove(this) : Task.CompletedTask;

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (Applier is { IsAlive: true } carrier)
            (carrier.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("");
        return base.AfterRemoved(oldOwner);
    }
}
