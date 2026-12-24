using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlackFlowSpire.Enemies.Definitions;

public abstract class FrostHunter : BlackFlowSpireEnemyModel
{
    protected abstract int BaseDamage { get; }
    protected abstract int FrozenBonus { get; }
    protected abstract int AttackFrame { get; }

    private Creature? ExposedTarget() => CombatState.PlayerCreatures
        .Where(c => c.IsHittable && FrozenPower.IsExposed(c)).OrderBy(c => c.CombatId).FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = new TargetedAttack(this, "FROST_STRIKE_MOVE",
            () => BaseDamage + (ExposedTarget() != null ? FrozenBonus : 0),
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", AttackFrame / 30f)) { PriorityTarget = ExposedTarget };
        strike.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike], strike);
    }
}
