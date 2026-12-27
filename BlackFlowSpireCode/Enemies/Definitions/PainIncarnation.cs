using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Stages.Definitions;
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

public abstract class CadejoBeast : BlackFlowSpireEnemyModel
{
    protected MoveState Bite(string id, int damage) =>
        new TargetedAttack(this, id, () => damage, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 0.8f))
        {
            PriorityTarget = () => TargetedAttack.PlayerSeats(CombatState).Where(c => c.IsHittable)
                .OrderByDescending(c => c.Block).FirstOrDefault()
        };

    protected MoveState Howl(string id, int total) => new(id, async _ =>
    {
        var players = TargetedAttack.PlayerSeats(CombatState).Where(c => c.IsHittable).ToArray();
        if (players.Length == 0) return;
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.8f);
        var context = new ThrowingPlayerChoiceContext();
        for (int i = 0; i < players.Length && Creature.IsAlive; i++)
            await CreatureCmd.Damage(context, players[i], NoPeaceStage.HowlShare(total, players.Length, i),
                ValueProp.Move, Creature, null, null);
    }, new HowlIntent(total));

    private sealed class HowlIntent(int total) : SingleAttackIntent(total)
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var text = ModLocalization.CreateLocString("ENEMIES.PAIN_INCARNATION.howl");
            text.Add("Total", (int)DamageCalc!());
            return text;
        }
    }
}

[RegisterMonster]
public sealed class PainIncarnation : CadejoBeast
{
    public override string SourceEnemyId => "enemy_2146_cadesd";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.PAIN_INCARNATION.name");
    public override int MinInitialHp => 46;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var howl = Howl("HOWL_MOVE", 16);
        var bite = Bite("BITE_MOVE", 15);
        howl.FollowUpState = bite;
        bite.FollowUpState = howl;
        return new MonsterMoveStateMachine([howl, bite], howl);
    }
}
