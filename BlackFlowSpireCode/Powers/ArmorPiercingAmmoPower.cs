using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class ArmorPiercingAmmoPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<ArsenalPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<ArsenalPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.ARMOR_PIERCING_AMMO.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.ARMOR_PIERCING_AMMO.description");

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Owner || Owner.Monster is not AgnirPriest { IsPerformingMove: true }) return;
        // A volley consumes a single round irrespective of party size.
        var targets = command.Results.SelectMany(hit => hit).Select(r => r.Receiver).Distinct().ToArray();
        await PowerCmd.Decrement(this);
        foreach (var target in targets.Where(c => c.IsAlive && c.IsPlayer))
            await PowerCmd.Apply<FrailPower>(choiceContext, target, 1, Owner, null);
    }
}
