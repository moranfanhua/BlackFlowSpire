using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class BrinePromoter : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_10044_wintun";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BRINE_PROMOTER.name");
    public override int MinInitialHp => 62;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var barrel = new TargetedAttack(actor, "BARREL_MOVE", () => 20, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 21f / 30f), splashDamage: () => 7,
            afterSequence: () =>
            {
                if (actor.Creature.IsAlive && actor is not HollowPlant { ActiveDisguise: null })
                    (actor.Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("B_");
                return Task.CompletedTask;
            });
        var melee = actor.SingleTargetAttack("MELEE_MOVE", () => 10,
            presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        barrel.FollowUpState = melee;
        melee.FollowUpState = melee;
        return new MonsterMoveStateMachine([barrel, melee], barrel);
    }
}
