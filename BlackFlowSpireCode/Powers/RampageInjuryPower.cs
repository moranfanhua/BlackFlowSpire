using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class RampageInjuryPower : BlackFlowSpireElementalInjuryPower
{
    public override string CustomIconPath => "res://BlackFlowSpire/Images/Collectibles/rogue_6_relic_fight_21.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.RAMPAGE_INJURY.title");
    public override LocString Description
    {
        get
        {
            var text = ModLocalization.CreateLocString("POWERS.RAMPAGE_INJURY.description");
            text.Add("Threshold", IsMutable && Owner != null ? Threshold(Owner) : ElementalInjuryRules.Threshold(false));
            return text;
        }
    }

    protected override Task StartBurst(PlayerChoiceContext context, Creature? applier, CardModel? card) =>
        PowerCmd.Apply<RampageBurstPower>(context, Owner, RampageProgress.Duration, applier, card);
}

[RegisterPower]
public sealed class RampageBurstPower : BlackFlowSpireElementalBurstPower
{
    internal override InjuryKind Injury => InjuryKind.Rampage;
    private RampageProgress Progress => GetInternalData<RampageProgress>();
    protected override object InitInternalData() => new RampageProgress();

    public override string CustomIconPath => "res://BlackFlowSpire/Images/Collectibles/rogue_6_relic_fight_23.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.RAMPAGE_BURST.title");
    public override LocString Description
    {
        get
        {
            bool monster = IsMutable && Owner?.IsMonster == true;
            var text = ModLocalization.CreateLocString(monster
                ? "POWERS.RAMPAGE_BURST.monster" : "POWERS.RAMPAGE_BURST.description");
            text.Add("Tick", IsMutable ? TickDamage : 2);
            return text;
        }
    }

    private int TickDamage => Owner?.IsMonster == true ? RampageProgress.MonsterDamage(Amount) : Progress.PlayerDamage;

    public override decimal ModifyMaxEnergy(Player player, decimal amount) =>
        player.Creature == Owner ? amount + 1 : amount;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        Owner.IsMonster && dealer == Owner && props.IsPoweredAttack() ? 2m : 0m;

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player.Creature == Owner && cardPlay.Card.Type == CardType.Attack && cardPlay.IsFirstInSeries)
            Progress.RecordAttack();
        return Task.CompletedTask;
    }

    protected override async Task TickBurst(PlayerChoiceContext context)
    {
        Flash();
        await CreatureCmd.Damage(context, Owner, TickDamage, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
    }
}
