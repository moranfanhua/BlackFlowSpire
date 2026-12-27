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
public sealed class MatteoGuard : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1409_bdguad_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MATTEO_GUARD.name");
    public override int MinInitialHp => 70;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        uint? marked = null;
        int sequence = 0;
        var mark = new MoveState("MARK_MOVE", targets =>
        {
            if (Creature.CombatId is not uint id) return Task.CompletedTask;
            marked = EnemyTargeting.Select(targets.Where(c => c.IsHittable && c.CombatId.HasValue)
                .Select(c => (c.CombatId!.Value, c.CurrentHp)), BlackFlowSpireEnemyTargetRule.RandomPlayer,
                TargetedAttack.TargetRandom(CombatState, id, "MARK_MOVE", sequence++));
            return Task.CompletedTask;
        }, new MarkIntent());
        var blast = new TargetedAttack(this, "BLAST_MOVE", () => 8, BlackFlowSpireEnemyTargetRule.RandomPlayer, 2,
            a => a.WithAttackerAnim("Skill", 56f / 30f).OnlyPlayAnimOnce(), splashDamage: () => 3,
            fixedTarget: () => marked);
        var strike = SingleTargetAttack("STRIKE_MOVE", () => 10, presentation: a => a.WithAttackerAnim("Attack", 0.5f));
        mark.FollowUpState = blast;
        blast.FollowUpState = strike;
        strike.FollowUpState = mark;
        return new MonsterMoveStateMachine([mark, blast, strike], mark);
    }

    private sealed class MarkIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.MATTEO_GUARD.mark");
    }
}
