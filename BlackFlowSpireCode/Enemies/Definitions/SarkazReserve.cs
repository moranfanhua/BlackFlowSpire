using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

public abstract class SarkazReserve : BlackFlowSpireEnemyModel
{
    private int _waits;

    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        var visuals = base.TryCreateCreatureVisuals();
        // Reserve a row for the standby eye below the native intent and damage label.
        visuals.GetNode<Marker2D>("IntentPos").Position += Vector2.Up * 56;
        SarkazVisuals.SetEye(visuals, awake: false);
        return visuals;
    }

    public override async Task AfterAddedToRoom()
    {
        await PowerCmd.Apply<SarkazStandbyPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
        if (SarkazAlarmPower.HasSounded(CombatState) && Creature.GetPower<SarkazStandbyPower>() is { } standby)
            await standby.Wake();
    }

    protected MoveState StandbyMove()
    {
        var wait = new MoveState("STANDBY_MOVE", _ =>
        {
            _waits++;
            return Task.CompletedTask;
        }, new SleepIntent());
        wait.FollowUpState = wait;
        return wait;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == CombatSide.Player && _waits >= 2 && Creature.GetPower<SarkazStandbyPower>() is { } standby
            ? standby.Wake() : Task.CompletedTask;
}
