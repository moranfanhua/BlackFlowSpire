using BlackFlowSpire.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class BuggyPassengerPower : TransportedAllyPower
{
    internal static bool IsIcefieldPassenger(Creature creature) => creature.Monster is FrostEdge or IcefieldWarden;

    protected override string Riding => "BUGGY_PASSENGER_MOVE";
    public override string CustomIconPath => ModelDb.Power<IntangiblePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<IntangiblePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.BUGGY_PASSENGER.title");
    public override LocString Description => ModLocalization.CreateLocString(this switch
    {
        { IsMutable: true, Applier.Monster: YueChangchen } => "POWERS.BUGGY_PASSENGER.yue",
        { IsMutable: true, Owner: { } rider } when IsIcefieldPassenger(rider) => "POWERS.BUGGY_PASSENGER.icefield",
        _ => "POWERS.BUGGY_PASSENGER.description"
    });
}

public abstract class TransportedAllyPower : ModPowerTemplate
{
    protected abstract string Riding { get; }
    private MoveState? _resume;
    private Color _color = Colors.White;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldAllowHitting(Creature creature) => creature != Owner;
    public override bool ShouldAllowTargeting(Creature target) => target != Owner;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        var monster = Owner.Monster!;
        _resume = monster.NextMove;
        if (BuggyPassengerPower.IsIcefieldPassenger(Owner) && _resume is TargetedAttack attack)
            attack.PreserveLockOnExit = true;
        var ride = new MoveState(Riding, _ => Task.CompletedTask, new SleepIntent());
        ride.FollowUpState = ride;
        // RollMove resolves even a self-loop through the registered state dictionary.
        ride.RegisterStates(monster.MoveStateMachine!.States);
        monster.SetMoveImmediate(ride, forceTransition: true);
        if (Owner.GetCreatureNode()?.Visuals.Body is EnemyBody body)
        {
            _color = body.Modulate;
            body.Modulate = new Color(_color, 0.3f);
        }
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        var monster = oldOwner.Monster!;
        if (monster.MoveStateMachine is { } machine)
        {
            if (oldOwner.IsAlive && monster.NextMove.Id == Riding && _resume != null)
            {
                // Wait out the release round. The next RollMove returns to the suspended attack.
                var resume = BuggyPassengerPower.IsIcefieldPassenger(oldOwner)
                    ? new MoveState("DISEMBARK_MOVE", _ => Task.CompletedTask, new SleepIntent()) { FollowUpState = _resume }
                    : _resume;
                monster.SetMoveImmediate(resume, forceTransition: true);
            }
            machine.States.Remove(Riding);
        }
        if (oldOwner.GetCreatureNode()?.Visuals.Body is EnemyBody body) body.Modulate = _color;
        return Task.CompletedTask;
    }
}
