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
public sealed class BladehelmEliteKnight : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1104_lfkght_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLADEHELM_ELITE_KNIGHT.name");
    public override int MinInitialHp => 70;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 40f / 30f;
    private bool _revived;

    public override bool ShouldDie(Creature creature) => creature != Creature || _revived;

    public override Task AfterPreventingDeath(Creature creature)
    {
        _revived = true;
        return CreatureCmd.Heal(creature, 25, playAnim: false);
    }

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var weaken = new MoveState("WEAKEN_MOVE", async targets =>
        {
            var target = targets.Where(c => c.IsAlive).OrderByDescending(c => c.GetPowerAmount<StrengthPower>())
                .ThenBy(c => c.CombatId).FirstOrDefault();
            if (target != null)
                await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), target, 2, actor.Creature, null);
        }, new WeakenIntent());
        var stab = actor.SingleTargetAttack("STAB_MOVE", () => 14, presentation: a => a.WithAttackerAnim("Attack", 29f / 30f));
        weaken.FollowUpState = stab;
        stab.FollowUpState = weaken;
        return new MonsterMoveStateMachine([weaken, stab], weaken);
    }

    private sealed class WeakenIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.BLADEHELM_ELITE_KNIGHT.weaken");
    }
}
