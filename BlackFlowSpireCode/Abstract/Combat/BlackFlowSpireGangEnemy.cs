using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlackFlowSpire.Abstract.Combat;

public abstract class BlackFlowSpireGangEnemy : BlackFlowSpireDisguiseTarget
{
    internal const string AttackMove = "GANG_ATTACK_MOVE";
    internal const string OverloadMove = "GANG_OVERLOAD_MOVE";

    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal abstract int Capacity { get; }
    protected abstract int Charge { get; }
    protected abstract int Damage { get; }
    protected abstract int AttackFrame { get; }
    protected abstract int OverloadDamage { get; }
    protected virtual int OverloadHits => 1;
    protected virtual int OverloadBlock => 0;

    protected internal override Task EnterDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Apply<GangEnergyPower>(new ThrowingPlayerChoiceContext(), actor.Creature, Capacity, actor.Creature, null);

    protected internal override Task LeaveDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Remove<GangEnergyPower>(actor.Creature);

    protected virtual void AnimateOverload(AttackCommand attack) =>
        attack.WithAttackerAnim("Attack", AttackFrame / 30f).OnlyPlayAnimOnce();

    protected virtual int CollectEnergy(GangEnergyPower power) => Charge;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        GangEnergyPower? Energy() => actor.Creature.GetPower<GangEnergyPower>();

        Task Recharge()
        {
            if (!actor.Creature.IsAlive || Energy() is not { } power) return Task.CompletedTask;
            return power.GainEnergy(CollectEnergy(power));
        }

        Task Discharge()
        {
            if (!actor.Creature.IsAlive || Energy() is not { } power) return Task.CompletedTask;
            power.Discharge();
            return OverloadBlock > 0
                ? CreatureCmd.GainBlock(actor.Creature, OverloadBlock, ValueProp.Unpowered, null)
                : Task.CompletedTask;
        }

        var basic = new TargetedAttack(actor, AttackMove, () => Damage, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", AttackFrame / 30f), afterSequence: Recharge);
        var overload = new TargetedAttack(actor, OverloadMove, () => OverloadDamage,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, OverloadHits, AnimateOverload, afterSequence: Discharge,
            additionalIntents: OverloadBlock > 0 ? [new DefendIntent()] : []);
        var next = new ConditionalBranchState("CHECK_GANG_ENERGY");
        next.AddState(overload, () => Energy()?.Full == true);
        next.AddState(basic, () => true);
        basic.FollowUpState = overload.FollowUpState = next;
        return new MonsterMoveStateMachine([basic, overload, next], next);
    }
}
