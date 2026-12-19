using BlackFlowSpire.Combat;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class UnhinderedGrowthPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<RegenPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<RegenPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.UNHINDERED_GROWTH.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.UNHINDERED_GROWTH.description");

    private GrowthProgress _growth;

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && props.IsPoweredAttack()) _growth.Interrupt();
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !Owner.IsAlive || !_growth.TryGrow(Amount)) return;
        Flash();
        (Owner.GetCreatureNode()?.Visuals.Body as EnemyBody)?.Play("Bigger");
        await CreatureCmd.GainMaxHp(Owner, 5); // Also heals by the actual increase.
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 2, Owner, null);
        await PowerCmd.Decrement(this);
    }
}
