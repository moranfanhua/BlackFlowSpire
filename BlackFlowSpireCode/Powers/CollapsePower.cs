using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Combat;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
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
public sealed class CollapsePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<ThornsPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<ThornsPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.COLLAPSE.title");
    private CollapseProgress Progress => GetInternalData<CollapseProgress>();
    protected override object InitInternalData() => new CollapseProgress();

    public override LocString Description
    {
        get
        {
            var text = ModLocalization.CreateLocString("POWERS.COLLAPSE.description");
            text.Add("Hits", IsMutable ? Progress.Hits : 0);
            text.Add("Stacks", IsMutable ? Progress.Stacks : 0);
            text.Add("Loss", IsMutable ? Progress.Loss : 0);
            return text;
        }
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && props.IsPoweredAttack() && Progress.Stacks < 5)
        {
            Progress.Hit();
            if (Progress.Hits % 3 == 0) Flash();
        }
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || !Owner.IsAlive || Progress.Loss == 0) return;
        await CreatureCmd.Damage(choiceContext, Owner, Progress.Loss, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
    }
}
