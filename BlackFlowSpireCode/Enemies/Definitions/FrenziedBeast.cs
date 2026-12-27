using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FrenziedBeast : BlackFlowSpireDisguiseTarget
{
    internal const string Bite = "FRENZIED_BITE_MOVE";
    internal const string Escape = "FLEE_MOVE";
    internal const string Rock = "ROCKFALL_MOVE";
    public override string SourceEnemyId => "enemy_1571_mirbst";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FRENZIED_BEAST.name");
    public override int MinInitialHp => 80;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    internal override string DeathAnimation => Creature?.GetPower<BeastRagePower>()?.SecondForm == true ? "Die_2" : "Die";

    protected internal override Task EnterDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Apply<BeastRagePower>(new ThrowingPlayerChoiceContext(), actor.Creature, 1, actor.Creature, null);

    protected internal override async Task LeaveDisguise(BlackFlowSpireEnemyModel actor)
    {
        await PowerCmd.Remove<BeastRagePower>(actor.Creature);
        foreach (var target in actor.Creature.CombatState!.Creatures)
            foreach (var mark in target.GetPowerInstances<PreyMarkPower>().Where(p => p.Applier == actor.Creature).ToArray())
                await PowerCmd.Remove(mark);
    }

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        BeastRagePower? Rage() => actor.Creature.GetPower<BeastRagePower>();
        var bite = new TargetedAttack(actor, Bite, () => 5, BlackFlowSpireEnemyTargetRule.RandomPlayer, 2,
            attack => attack.WithAttackerAnim("Attack", 19f / 30f).OnlyPlayAnimOnce(),
            afterSequence: () => Rage()?.Advance(BeastPhase.Rage) ?? Task.CompletedTask)
        {
            PriorityTarget = () => Rage()?.Retaliation
        };
        var flee = new MoveState(Escape, _ => Rage()?.Advance(BeastPhase.Escape) ?? Task.CompletedTask, new SleepIntent());
        var rock = new TargetedAttack(actor, Rock, () => 10, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Skill", 66f / 30f),
            afterSequence: () => Rage()?.Advance(BeastPhase.Extreme) ?? Task.CompletedTask)
        {
            PriorityTarget = () => Rage()?.TopAttacker
        };
        MoveState Sweep(string id) => new(id, async _ =>
        {
            await DamageCmd.Attack(12).FromMonster(actor).WithAttackerAnim("Attack_2", 24f / 30f).Execute(null);
            if (Rage() is { } power) await power.Advance(BeastPhase.Extreme);
        }, new SingleAttackIntent(12));
        var first = Sweep("FIRST_SWEEP_MOVE");
        var last = Sweep("LAST_SWEEP_MOVE");
        var phase = new ConditionalBranchState("BEAST_PHASE");
        phase.AddState(first, () => Rage()?.SecondForm == true);
        phase.AddState(flee, () => Rage()?.Phase == BeastPhase.Escape);
        phase.AddState(bite, () => true);
        bite.FollowUpState = flee.FollowUpState = phase;
        first.FollowUpState = rock;
        rock.FollowUpState = last;
        last.FollowUpState = first;
        return new MonsterMoveStateMachine([phase, bite, flee, first, rock, last], bite);
    }
}
