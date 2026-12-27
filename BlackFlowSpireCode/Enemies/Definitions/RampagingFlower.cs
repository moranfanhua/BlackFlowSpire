using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class RampagingFlower : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_10003_trwlpl";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.RAMPAGING_FLOWER.name");
    public override int MinInitialHp => 48;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override Task LeaveDisguise(BlackFlowSpireEnemyModel actor) =>
        actor.Creature.GetPower<DigestionPower>()?.Rescue() ?? Task.CompletedTask;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var eat = actor.SingleTargetAttack("DEVOUR_MOVE", () => 12, presentation: cmd =>
        {
            cmd.WithAttackerAnim("Attack_Begin", 24f / 30f);
            cmd.BeforeDamage(() => DigestionPower.Swallow(actor, cmd.SingleTarget));
        }, additionalIntents: [new DevourIntent()]);
        var check = new ConditionalBranchState("CHECK_MEAL");
        var digest = new MoveState("DIGEST_MOVE", _ => actor.Creature.GetPower<DigestionPower>() is { } meal
            ? PowerCmd.Decrement(meal) : Task.CompletedTask, new SleepIntent());
        var finish = new MoveState("FINISH_MOVE", _ =>
            actor.Creature.GetPower<DigestionPower>()?.Finish() ?? Task.CompletedTask, new HealIntent());
        eat.FollowUpState = check;
        check.AddState(digest, () => actor.Creature.GetPower<DigestionPower>() != null);
        check.AddState(eat, () => true);
        digest.FollowUpState = finish;
        finish.FollowUpState = eat;
        return new MonsterMoveStateMachine([eat, check, digest, finish], eat);
    }

    private sealed class DevourIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.RAMPAGING_FLOWER.devour");
    }
}
