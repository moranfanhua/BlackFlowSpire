using BlackFlowSpire.Enemies;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class BoarChargePower : ModPowerTemplate
{
    internal const int Threshold = 15;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<VigorPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<VigorPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.BOAR_CHARGE.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.BOAR_CHARGE.description");

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (Owner.GetCreatureNode()?.Visuals.Body is EnemyBody body) body.SetForm("Run_");
        return Task.CompletedTask;
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0 || !creature.IsAlive || creature.Monster!.IsPerformingMove) return;
        var broken = -delta >= Amount;
        if (broken) await PowerCmd.Remove(this);
        else await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), this, delta, creature, null);
        if (broken && creature.GetCreatureNode() is { } node) await node.RefreshIntents();
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.IsAlive && oldOwner.GetCreatureNode()?.Visuals.Body is EnemyBody body) body.SetForm("");
        return Task.CompletedTask;
    }
}
