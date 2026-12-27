using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazSentinelLeader : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1073_dscout_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_SENTINEL_LEADER.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<SarkazAlarmPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    internal void StartAttacking() =>
        SetMoveImmediate((MoveState)MoveStateMachine!.States["SIGNAL_MOVE"], forceTransition: true);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var watch = new MoveState("WATCH_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var signal = SingleTargetAttack("SIGNAL_MOVE", () => 8,
            presentation: attack => attack.WithAttackerAnim("Skill", 12f / 30f));
        watch.FollowUpState = watch;
        signal.FollowUpState = signal;
        return new MonsterMoveStateMachine([watch, signal], watch);
    }
}
