using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BlackFlowSpire.Abstract.Combat;

/// <summary>A monster whose moves can be performed by its own creature or by a disguise.</summary>
public abstract class BlackFlowSpireDisguiseTarget : BlackFlowSpireEnemyModel
{
    // Keep the effect on the temporary visuals so revealing the owner removes it with the disguise.
    internal NCreatureVisuals CreateDisguiseVisuals()
    {
        var visuals = TryCreateCreatureVisuals();
        var effect = GD.Load<PackedScene>("res://BlackFlowSpire/Animations/Enemies/HollowPlant/Disguise.tscn");
        visuals.AddChild(effect.Instantiate<Node2D>());
        return visuals;
    }

    internal virtual bool MimicInitialHp => false;
    internal virtual bool ConcealsActor(BlackFlowSpireEnemyModel actor) => false;

    // The template may be shared. Attach state only to the actual combatant.
    protected internal virtual Task EnterDisguise(BlackFlowSpireEnemyModel actor) => Task.CompletedTask;
    protected internal virtual Task LeaveDisguise(BlackFlowSpireEnemyModel actor) => Task.CompletedTask;

    public override Task AfterAddedToRoom() => EnterDisguise(this);

    protected internal abstract MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor);

    protected internal virtual Task UpdateDisguiseMoves(BlackFlowSpireEnemyModel actor, ICombatState combat) => Task.CompletedTask;

    protected sealed override MonsterMoveStateMachine GenerateMoveStateMachine() => BuildDisguiseMoves(this);

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        UpdateDisguiseMoves(this, combatState);
}
