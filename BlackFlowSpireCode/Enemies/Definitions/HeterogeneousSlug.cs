using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HeterogeneousSlug : ShelledSlug
{
    protected override int GuardAmount => 5;
    protected override int AttackAmount => 5;
    internal override int CounterDamage => 2;

    public override string SourceEnemyId => "enemy_10126_rkbomb";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HETEROGENEOUS_SLUG.name");
    public override int MinInitialHp => 20;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
}

public abstract class ShelledSlug : BlackFlowSpireEnemyModel
{
    protected abstract int GuardAmount { get; }
    protected abstract int AttackAmount { get; }
    internal abstract int CounterDamage { get; }
    private const string Effects = "res://BlackFlowSpire/Animations/Enemies/HeterogeneousSlug/";
    private const string Bite = "BITE_MOVE";
    private const string Guard = "GUARD_MOVE";
    private bool _exposed;

    public override string SourceEnemyId => "enemy_10126_rkbomb";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HETEROGENEOUS_SLUG.name");
    public override int MinInitialHp => 20;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => _exposed ? 1f : 35f / 30f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<HeterogeneousShellPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        var visuals = base.TryCreateCreatureVisuals();
        if (_exposed && visuals.Body is EnemyBody body) body.SetForm("B_");
        return visuals;
    }

    // Reserved for the miner mechanic. Player hits never advance or trigger this transition.
    internal async Task BreakShell()
    {
        if (_exposed || !Creature.IsAlive) return;
        _exposed = true;
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("B_", "Trans");
        PlayEffect(Creature, "Break");
        if (NextMove.Id == Guard && MoveStateMachine?.States[Bite] is MoveState bite)
            SetMoveImmediate(bite, forceTransition: true);
        if (Creature.GetPower<HeterogeneousShellPower>() is { } shell) await PowerCmd.Remove(shell);
    }

    internal static void PlayEffect(Creature target, string effect, bool atFeet = false)
    {
        if (target.GetCreatureNode() is not { } node || target.GetVfxContainer() is not { } layer) return;
        var anchor = atFeet ? node.Visuals.GlobalPosition : node.VfxSpawnPosition;
        layer.AddChild(EnemyVisuals.CreateEffect(Effects + effect + ".tscn", layer.GetGlobalTransform().AffineInverse() * anchor));
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var guard = new MoveState(Guard, _ => CreatureCmd.GainBlock(Creature, GuardAmount, ValueProp.Unpowered, null),
            new DefendIntent());
        var bite = SingleTargetAttack(Bite, () => AttackAmount, presentation: attack =>
            attack.WithAttackerAnim("Attack", 16f / 30f).AfterAttackerAnim(() =>
            {
                PlayEffect(Creature, "Attack", atFeet: true);
                if (attack.SingleTarget is { } victim) PlayEffect(victim, "Impact");
                return Task.CompletedTask;
            }));
        var phase = new ConditionalBranchState("SHELL_PHASE");
        phase.AddState(bite, () => _exposed);
        phase.AddState(guard, () => true);
        guard.FollowUpState = bite;
        bite.FollowUpState = phase;
        return new MonsterMoveStateMachine([phase, guard, bite], phase);
    }
}
