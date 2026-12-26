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
public sealed class FieldMouseWarrior : ValveHunter
{
    public override string SourceEnemyId => "enemy_1396_dhdts_2";
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FIELD_MOUSE_WARRIOR.name");
    public override int MinInitialHp => 54;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _charged;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bash = Strike("BASH_MOVE", 11, 11, 18);
        var rush = Strike("RUSH_MOVE", 18, 18, 18);
        bash.FollowUpState = rush.FollowUpState = bash;
        return new MonsterMoveStateMachine([bash, rush], bash);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (!_charged && creature == Creature && delta < 0 && Creature.IsAlive &&
            MoveStateMachine?.States["RUSH_MOVE"] is MoveState rush)
        {
            _charged = true;
            SetMoveImmediate(rush, forceTransition: true);
        }
        return Task.CompletedTask;
    }
}
