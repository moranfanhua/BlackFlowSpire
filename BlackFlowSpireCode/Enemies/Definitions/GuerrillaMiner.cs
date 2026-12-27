using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class GuerrillaMiner : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_3010_mcreep";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GUERRILLA_MINER.name");
    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    // Use an enemy formation slot for AI turns, but never account for the miner as a
    // player, a civilian escape, or an enemy kill. Only hostile attacks can select it.
    internal override bool RetreatWhenAlone => true;
    internal static bool IsFriendlyTarget(Creature unit) =>
        HollowPlant.IsCivilian(unit) || unit is { IsAlive: true, Monster: GuerrillaMiner or CommandTerminal };

    public override bool ShouldAllowHitting(Creature creature) => creature != Creature;
    public override bool ShouldAllowTargeting(Creature target) => target != Creature;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var mine = new MoveState("MINE_MOVE", async _ =>
        {
            var target = CombatState.Enemies.Where(c => c.IsHittable && c.Monster is not GuerrillaMiner)
                .OrderByDescending(c => c.HasPower<HeterogeneousShellPower>())
                .ThenByDescending(c => c.Monster is ElitePathfinderCaster).ThenBy(c => c.CombatId).FirstOrDefault();
            if (target == null) return;
            await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), target, 8, ValueProp.Unpowered, Creature, null, null);
            if (target.IsAlive && target.Monster is ShelledSlug slug) await slug.OnMined();
        }, new BuffIntent());
        mine.FollowUpState = mine;
        return new MonsterMoveStateMachine([mine], mine);
    }
}
