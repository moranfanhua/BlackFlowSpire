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
public sealed class DublinnEvocatorLeader : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1176_dusocr_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.DUBLINN_EVOCATOR_LEADER.name");
    public override int MinInitialHp => 44;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var charge = new MoveState("KINDLE_MOVE", _ =>
            CreatureCmd.GainBlock(Creature, 6, ValueProp.Unpowered, null), new KindleIntent());
        var fire = new MoveState("PURIFYING_FLAME_MOVE", async _ =>
        {
            await DamageCmd.Attack(12).FromMonster(this).WithAttackerAnim("Skill", 23f / 30f).Execute(null);
        }, new SingleAttackIntent(12), new DebuffIntent());
        charge.FollowUpState = fire;
        fire.FollowUpState = charge;
        return new MonsterMoveStateMachine([charge, fire], charge);
    }

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        foreach (var victim in command.Results.SelectMany(hit => hit).Where(r => r.UnblockedDamage > 0)
                     .Select(r => r.Receiver).Where(c => c.IsAlive && c.Player != null).Distinct())
        {
            await BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>(context, victim, 500, Creature);
            if (victim.IsAlive && Creature.IsAlive)
                await PowerCmd.Apply<WeakPower>(context, victim, 1, Creature, null);
        }
    }

    private sealed class KindleIntent : DefendIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.DUBLINN_EVOCATOR_LEADER.kindle");
    }
}
