using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class StrongLiquorAssistant : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1264_durgrd_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STRONG_LIQUOR_ASSISTANT.name");
    public override int MinInitialHp => 34;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const string Slap = "SLAP_MOVE";
    private const string DoubleSlap = "DOUBLE_SLAP_MOVE";
    // Null until the first HP loss. Zero means both empowered actions have been spent.
    private int? _remaining;
    private uint? _pendingTarget;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Animate(AttackCommand attack) => attack.WithAttackerAnim("Attack", 13f / 30f);
        var slap = SingleTargetAttack(Slap, () => 8, presentation: Animate);
        var combo = new TargetedAttack(this, DoubleSlap, () => 5, BlackFlowSpireEnemyTargetRule.RandomPlayer,
            2, Animate, afterSequence: () =>
            {
                _remaining--;
                _pendingTarget = null;
                return Task.CompletedTask;
            })
        {
            PriorityTarget = () => _pendingTarget is uint id ? CombatState.GetCreature(id) : null
        };
        var choose = new ConditionalBranchState("CHECK_DOUBLE_SLAP");
        choose.AddState(combo, () => _remaining > 0);
        choose.AddState(slap, () => true);
        slap.FollowUpState = combo.FollowUpState = choose;
        return new MonsterMoveStateMachine([slap, combo, choose], slap);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Creature || !creature.IsAlive || delta >= 0 || _remaining != null) return Task.CompletedTask;
        _remaining = 2;
        return RefreshSlap();
    }

    // A stun may have postponed the pending slap when the first HP loss occurred.
    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == CombatSide.Player && _remaining > 0 ? RefreshSlap() : Task.CompletedTask;

    private Task RefreshSlap()
    {
        if (!IsPerformingMove && NextMove.Id == Slap && MoveStateMachine?.States[DoubleSlap] is MoveState combo)
        {
            _pendingTarget = NextMove.Intents.OfType<ILockedIntent>().First().LockedTarget?.CombatId;
            SetMoveImmediate(combo, forceTransition: true);
        }
        return Task.CompletedTask;
    }
}
