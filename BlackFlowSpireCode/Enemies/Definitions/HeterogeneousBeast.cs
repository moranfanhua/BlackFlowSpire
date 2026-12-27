using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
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
public sealed class HeterogeneousBeast : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10127_rkmbst";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HETEROGENEOUS_BEAST.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Bite = "BITE_MOVE";
    private bool _exposed;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<BeastShellPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        var visuals = base.TryCreateCreatureVisuals();
        if (_exposed && visuals.Body is EnemyBody body) body.SetForm("B_");
        return visuals;
    }

    // Reserved for the miner mechanic, independent of player attack count.
    internal async Task BreakShell()
    {
        if (_exposed || !Creature.IsAlive) return;
        _exposed = true;
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("B_", "Trans");
        if (MoveStateMachine?.States[Bite] is MoveState bite)
            SetMoveImmediate(bite, forceTransition: true);
        if (Creature.GetPower<BeastShellPower>() is { } shell) await PowerCmd.Remove(shell);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Animate(AttackCommand attack) => JungleVisuals.Attack(attack, 24, "Bite", "Claw");
        var claw = SingleTargetAttack("CLAW_MOVE", () => 4, hits: 3, presentation: Animate);
        var bite = SingleTargetAttack(Bite, () => 8, presentation: Animate);
        claw.FollowUpState = claw;
        bite.FollowUpState = bite;
        return new MonsterMoveStateMachine([claw, bite], _exposed ? bite : claw);
    }
}
