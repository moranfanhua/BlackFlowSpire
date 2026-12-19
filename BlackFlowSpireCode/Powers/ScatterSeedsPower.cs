using BlackFlowSpire.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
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
public sealed class ScatterSeedsPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<ThornsPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<ThornsPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.SCATTER_SEEDS.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.SCATTER_SEEDS.description");

    private bool _splitting;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (_splitting || target != Owner || Owner.Monster is not RoamingLeaf leaf) return;
        var action = BranchRules.OnHit(Amount, Owner.IsAlive, props.IsPoweredAttack());
        if (action == ScatterResult.Ignore) return;
        if (action == ScatterResult.Count)
        {
            await PowerCmd.Decrement(this);
            return;
        }

        _splitting = true;
        Flash();
        await leaf.Split();
    }
}
