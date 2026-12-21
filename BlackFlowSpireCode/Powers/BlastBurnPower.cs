using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class BlastBurnPower : ModPowerTemplate
{
    private const int Limit = 3;
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<FlameBarrierPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<FlameBarrierPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.BLAST_BURN.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.BLAST_BURN.description");

    internal static Task Inflict(PlayerChoiceContext context, Creature target, Creature source, int stacks)
    {
        int amount = Math.Min(stacks, Limit - target.GetPowerAmount<BlastBurnPower>());
        return amount > 0 ? PowerCmd.Apply<BlastBurnPower>(context, target, amount, source, null) : Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != Owner.Side || !Owner.IsAlive || !participants.Contains(Owner)) return;
        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, 2 * Amount, ValueProp.Unpowered, null, null);
        if (Owner.IsAlive && Owner.Powers.Contains(this)) await PowerCmd.Decrement(this);
    }
}
