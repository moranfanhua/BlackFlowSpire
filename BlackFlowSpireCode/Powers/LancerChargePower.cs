using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Enemies;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class LancerChargePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<VigorPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<VigorPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.LANCER_CHARGE.title");
    public override LocString Description => ModLocalization.CreateLocString(IsMutable && Owner?.Monster is SarkazLancerLeader
        ? "POWERS.LANCER_LEADER_CHARGE.description" : "POWERS.LANCER_CHARGE.description");

    protected override object InitInternalData() => new HashSet<CardModel>();
    private HashSet<CardModel> Counted => GetInternalData<HashSet<CardModel>>();

    internal void StartRun()
    {
        if (Owner.GetCreatureNode()?.Visuals.Body is not EnemyBody body) return;
        body.LoopSpeed = 1.5f;
        body.SetForm("Run_");
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.IsFirstInSeries) Counted.Remove(cardPlay.Card);
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || !Owner.IsAlive || !props.IsPoweredAttack() || cardSource?.Type != CardType.Attack ||
            !Owner.Powers.Contains(this) || !Counted.Add(cardSource)) return;
        await PowerCmd.Decrement(this);
        if (Owner.GetCreatureNode() is not { } node) return;
        if (node.Visuals.Body is EnemyBody body) body.LoopSpeed = 1;
        await node.RefreshIntents();
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.IsAlive && oldOwner.GetCreatureNode()?.Visuals.Body is EnemyBody body)
        {
            body.LoopSpeed = 1;
            body.SetForm("");
        }
        return Task.CompletedTask;
    }
}
