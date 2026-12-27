using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Cards;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.BattleEnvironments.Definitions;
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
public sealed class FarmedSlug : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10001_trslim";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FARMED_SLUG.name");
    public override int MinInitialHp => 17;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _running;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (!_running && creature == Creature && creature.IsAlive && delta < 0 && creature.CurrentHp * 2 < creature.MaxHp)
        {
            _running = true;
            SetMoveImmediate((MoveState)MoveStateMachine!.States["RUN_MOVE"], forceTransition: true);
        }
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 5, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var run = new MoveState("RUN_MOVE", _ => CreatureCmd.TriggerAnim(Creature, "Skill_Begin", 0.3f), new EscapeIntent());
        var leave = new MoveState("LEAVE_MOVE", _ => CreatureCmd.Escape(Creature), new EscapeIntent());
        bite.FollowUpState = bite;
        run.FollowUpState = leave;
        leave.FollowUpState = leave;
        return new MonsterMoveStateMachine([bite, run, leave], bite);
    }
}
