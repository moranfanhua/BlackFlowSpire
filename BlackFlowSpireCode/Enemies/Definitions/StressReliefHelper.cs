using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class StressReliefHelper : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10119_ymgbxm";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STRESS_RELIEF_HELPER.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var attack = SingleTargetAttack("SMASH_MOVE", () => 32,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 18f / 30f));
        static MoveState Wait(string id, MoveState next) =>
            new(id, _ => Task.CompletedTask, new SleepIntent()) { FollowUpState = next };

        var rest = Wait("REST_MOVE", attack);
        var second = Wait("WAIT_TWO_MOVE", rest);
        var first = Wait("WAIT_ONE_MOVE", second);
        attack.FollowUpState = rest;
        return new MonsterMoveStateMachine([first, second, rest, attack], first);
    }
}
