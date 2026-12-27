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
public sealed class DangerousCasterPrisoner : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1120_vofwiz_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.DANGEROUS_CASTER_PRISONER.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 35f / 30f;
    private bool _released;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, MegaCrit.Sts2.Core.Entities.Cards.CardPlay? cardPlay) =>
        !_released && Creature.IsAlive && dealer != Creature && dealer?.Side == Creature.Side &&
        props.IsPoweredAttack() ? 2 : 0;

    internal void Release()
    {
        if (_released || !Creature.IsAlive) return;
        _released = true;
        if (!IsPerformingMove && NextMove.Id is "BOUND_MOVE" or "BREAK_MOVE" &&
            MoveStateMachine?.States["BOLT_MOVE"] is MoveState bolt)
            SetMoveImmediate(bolt, forceTransition: true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bound = new MoveState("BOUND_MOVE", _ => Task.CompletedTask, new ChainIntent());
        var escape = new MoveState("BREAK_MOVE", _ =>
        {
            Release();
            return Task.CompletedTask;
        }, new ChainIntent());
        var bolt = MultiTargetAttack("BOLT_MOVE", () => 12, 2, a => a.WithAttackerAnim("Attack", 17f / 30f));
        var check = new ConditionalBranchState("CHECK_CHAINS");
        check.AddState(bolt, () => _released);
        check.AddState(escape, () => true);
        bound.FollowUpState = check;
        escape.FollowUpState = bolt.FollowUpState = bolt;
        return new MonsterMoveStateMachine([bound, escape, bolt, check], bound);
    }

    private sealed class ChainIntent : SleepIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.DANGEROUS_CASTER_PRISONER.bound");
    }
}
