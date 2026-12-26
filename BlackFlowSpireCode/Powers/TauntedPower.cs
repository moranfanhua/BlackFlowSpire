using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class TauntedPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;
    public override string CustomIconPath => "res://BlackFlowSpire/Images/Collectibles/rogue_6_relic_fight_18.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.TAUNTED.title");
    public override LocString Description => ModLocalization.CreateLocString((IsMutable ? Applier?.Monster : null) switch
    {
        BloodyChef => "POWERS.TAUNTED.chef",
        DublinnGuardElite => "POWERS.TAUNTED.guard",
        _ => "POWERS.TAUNTED.description"
    });

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) =>
        side == Owner.Side && Applier?.Monster is not DublinnGuardElite ? PowerCmd.Remove(this) : Task.CompletedTask;

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) =>
        creature == Applier && !wasRemovalPrevented ? PowerCmd.Remove(this) : Task.CompletedTask;

    // Both manual selection and PlayCardAction validate the card here. Never change global hittability.
    [HarmonyPatch(typeof(CardModel), nameof(CardModel.IsValidTarget))]
    private static class TargetRestriction
    {
        private static void Postfix(CardModel __instance, Creature? target, ref bool __result)
        {
            if (!__result || __instance.Type != CardType.Attack || __instance.TargetType != TargetType.AnyEnemy) return;
            foreach (var taunt in __instance.Owner.Creature.GetPowerInstances<TauntedPower>())
            {
                if (taunt.Applier is not { IsHittable: true } source) continue;
                if (target == source)
                {
                    __result = true;
                    return;
                }
                __result = false;
            }
        }
    }
}
