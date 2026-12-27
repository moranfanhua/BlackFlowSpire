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
public sealed class TacticalDefender : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1142_mershd";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TACTICAL_DEFENDER.name");
    public override int MinInitialHp => 72;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _calledAnvil;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 14, ValueProp.Unpowered, null),
            new DefendIntent());
        var bash = SingleTargetAttack("BASH_MOVE", () => 14, presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        guard.FollowUpState = bash;
        bash.FollowUpState = guard;
        return new MonsterMoveStateMachine([guard, bash], guard);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (_calledAnvil || creature != Creature || !creature.IsAlive || delta >= 0 ||
            creature.CurrentHp * 2 > creature.MaxHp) return Task.CompletedTask;
        _calledAnvil = true;
        return SummonUnique<AnvilDrone>();
    }
}
