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
public sealed class BravePaladirus : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10163_mnctur_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BRAVE_PALADIRUS.name");
    public override int MinInitialHp => 72;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        Creature? marked = null;
        var mark = new MoveState("MARK_MOVE", targets =>
        {
            marked = targets.Where(c => c.IsHittable).OrderBy(c => c.Block).ThenBy(c => c.CombatId).FirstOrDefault();
            return CreatureCmd.TriggerAnim(Creature, "Skill", 0.5f);
        }, new MarkIntent());
        var rush = new TargetedAttack(this, "RUSH_MOVE", () => 22, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 1f)) { PriorityTarget = () => marked };
        mark.FollowUpState = rush;
        rush.FollowUpState = mark;
        return new MonsterMoveStateMachine([mark, rush], mark);
    }

    private bool _stagger;

    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker == Creature && NextMove.Id == "RUSH_MOVE")
            _stagger = command.SingleTarget?.Block >= 15;
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!_stagger || side != Creature.Side || !Creature.IsAlive) return Task.CompletedTask;
        _stagger = false;
        return CreatureCmd.Stun(Creature, "MARK_MOVE");
    }

    private sealed class MarkIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.BRAVE_PALADIRUS.mark");
    }
}
