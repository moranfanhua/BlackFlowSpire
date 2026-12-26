using BlackFlowSpire.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class SlugExplosionPower : ModPowerTemplate
{
    private bool _spent;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<ExplosivePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<ExplosivePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString(
        IsMutable && Owner?.Monster is CabbageSeed ? "POWERS.IGNITED.title" : "POWERS.SLUG_EXPLOSION.title");
    public override LocString Description
    {
        get
        {
            var key = (IsMutable ? Owner?.Monster : null) switch
            {
                CabbageGrass => "grass",
                FrostSlug => "frost",
                RadiantSlug => "radiant",
                _ => "description"
            };
            var text = ModLocalization.CreateLocString("POWERS.SLUG_EXPLOSION." + key);
            text.Add("Damage", IsMutable ? Amount : 0);
            if (key == "grass") text.Add("Burn", CabbageGrass.BurnInjury);
            return text;
        }
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Owner || wasRemovalPrevented || _spent) return;
        _spent = true;
        var combat = CombatState;
        var targets = combat.PlayerCreatures.Where(c => c.IsAlive).ToArray();
        if (Owner.GetCreatureNode() != null)
        {
            SfxCmd.Play("event:/sfx/enemy/enemy_attacks/living_fog/living_fog_explode");
            NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(NFireSmokePuffVfx.Create(Owner));
        }

        // As in ExplosivePower, a dead dealer would cause CreatureCmd to skip all damage.
        await CreatureCmd.Damage(choiceContext, targets, Amount, ValueProp.Unpowered, null, null, null);
        if (creature.Monster is CabbageGrass)
        {
            // Ignited grass burns the party even when the explosion is fully blocked.
            foreach (var target in targets.Where(c => c.IsAlive).OrderBy(c => c.CombatId))
                await BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>(
                    choiceContext, target, CabbageGrass.BurnInjury, creature);
        }
        else if (creature.Monster is FrostSlug)
        {
            foreach (var target in targets)
                if (target.IsAlive && target.GetPower<FrozenPower>() == null)
                    await PowerCmd.Apply<ColdPower>(choiceContext, target, 1, creature, null);
        }
        else if (creature.Monster is RadiantSlug)
        {
            foreach (var ally in combat.Enemies.OrderBy(c => c.CombatId).ToArray())
            {
                if (ally == creature || !ally.IsAlive) continue;
                var receiver = ally.Monster as IEnemyEnergyReceiver ?? ally.Powers.OfType<IEnemyEnergyReceiver>().FirstOrDefault();
                if (receiver != null) await receiver.GainEnergy(1);
            }
        }
    }
}
