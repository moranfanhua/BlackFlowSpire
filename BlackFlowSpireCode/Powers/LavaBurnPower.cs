using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class LavaBurnPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<FlameBarrierPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<FlameBarrierPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.LAVA_BURN.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.LAVA_BURN.description");

    internal static async Task Refresh(PlayerChoiceContext context, Creature target, Creature source)
    {
        var remaining = target.GetPowerAmount<LavaBurnPower>();
        if (remaining < 2) await PowerCmd.Apply<LavaBurnPower>(context, target, 2 - remaining, source, null);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != Owner.Side || !Owner.IsAlive || !participants.Contains(Owner)) return;
        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, 3, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
        if (Owner.IsAlive && Owner.Powers.Contains(this)) await PowerCmd.Decrement(this);
    }
}
