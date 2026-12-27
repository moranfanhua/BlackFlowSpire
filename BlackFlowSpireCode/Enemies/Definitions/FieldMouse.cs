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

public abstract class ValveHunter : BlackFlowSpireEnemyModel
{
    // The environment may supply a destructible valve. A missing or destroyed valve leaves the player lock intact.
    internal Func<Creature?>? FindValve { get; set; }
    private Creature? Valve => FindValve?.Invoke() is { IsHittable: true } c && c.CombatState == CombatState ? c : null;

    protected MoveState Strike(string id, int damage, int valveDamage, int frame, Func<Task>? afterSequence = null) =>
        new TargetedAttack(this, id, () => Valve == null ? damage : valveDamage,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, a => a.WithAttackerAnim("Attack", frame / 30f),
            afterSequence: afterSequence)
        {
            PriorityTarget = () => Valve
        };
}

[RegisterMonster]
public sealed class FieldMouse : ValveHunter
{
    public override string SourceEnemyId => "enemy_1395_dhxts";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FIELD_MOUSE.name");
    public override int MinInitialHp => 26;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal bool OnPollutedSoil { get; set; }

    public override bool ShouldAllowTargeting(Creature target) =>
        target != Creature || !OnPollutedSoil || !CombatState.Enemies.Any(c => c != Creature && c.IsAlive &&
            c.Monster is not FieldMouse { OnPollutedSoil: true });

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = Strike("BITE_MOVE", 7, 6, 11);
        bite.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite], bite);
    }
}
