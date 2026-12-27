using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class LightningNinja : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10113_ymgung";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.LIGHTNING_NINJA.name");
    public override int MinInitialHp => 28;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Lightning = "LIGHTNING_MOVE";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Ground(AttackCommand attack) => attack.WithAttackerAnim("Attack", 14f / 30f);
        var toss = SingleTargetAttack("THROW_MOVE", () => 6, presentation: Ground);
        var thrust = SingleTargetAttack("THRUST_MOVE", () => 9, presentation: Ground);
        var lightning = SingleTargetAttack(Lightning, () => 4, hits: 2,
            presentation: attack => attack.WithAttackerAnim("Land", 39f / 30f).OnlyPlayAnimOnce());
        ConditionalBranchState Next(string id, MoveState ground)
        {
            var branch = new ConditionalBranchState(id);
            branch.AddState(lightning, () => Creature.GetPower<FlightPower>() != null);
            branch.AddState(ground, () => true);
            return branch;
        }
        var afterThrow = Next("AFTER_THROW", thrust);
        var afterThrust = Next("AFTER_THRUST", toss);
        toss.FollowUpState = afterThrow;
        thrust.FollowUpState = afterThrust;
        lightning.FollowUpState = toss;
        return new MonsterMoveStateMachine([toss, thrust, lightning, afterThrow, afterThrust], toss);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove || !Creature.IsAlive) return;
        if (NextMove.Id == Lightning)
        {
            if (Creature.GetPower<FlightPower>() is { } flight) await PowerCmd.Remove(flight);
            SetAirborne(false);
        }
        else if (FullyBlocked(command))
        {
            await PowerCmd.Apply<FlightPower>(choiceContext, Creature, 1, Creature, null);
            SetAirborne(true);
        }
    }

    private void SetAirborne(bool flying)
    {
        if (Creature.GetCreatureNode() is not { } node || node.Visuals.Body is not EnemyBody body) return;
        body.SetForm(flying ? "Air_" : "", flying ? "Jump" : null);
        // Jump frame 14 lifts the feet 167 model pixels above the idle baseline.
        EnemyVisuals.SetAnchorOffset(node, flying ? Vector2.Up * 167 : Vector2.Zero);
    }
}
