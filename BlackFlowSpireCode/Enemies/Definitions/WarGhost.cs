using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class WarGhost : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1144_merlgd";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WAR_GHOST.name");
    public override int MinInitialHp => 70;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 37f / 30f;
    private bool _calledAnvil;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var opening = new TargetedAttack(this, "DISPATCH_MOVE", () => 10, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 24f / 30f), afterSequence: () => SummonUnique<FragmentDrone>(),
            additionalIntents: [new SummonIntent()]);
        var pass = new MoveState("PASS_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var stab = SingleTargetAttack("BACKSTAB_MOVE", () => 18, presentation: a => a.WithAttackerAnim("Attack", 24f / 30f));
        opening.FollowUpState = pass;
        pass.FollowUpState = stab;
        stab.FollowUpState = pass;
        return new MonsterMoveStateMachine([opening, pass, stab], opening);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (_calledAnvil || creature != Creature || !creature.IsAlive || delta >= 0 ||
            creature.CurrentHp * 2 > creature.MaxHp) return Task.CompletedTask;
        _calledAnvil = true;
        return SummonUnique<AnvilDrone>();
    }
}
