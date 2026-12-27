using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FreeSpiritedDummy : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10100_crrol_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FREE_SPIRITED_DUMMY.name");
    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const string Strike = "STRIKE_MOVE";
    private const string Pose = "POSE_MOVE";
    private VulnerablePower? _cameraStack;
    private int _lastExposure = -1;

    public override async Task AfterAddedToRoom()
    {
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<CameraFocusPower>(context, Creature, 1, Creature, null);
        await UpdateFocus(context);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = AllTargetAttack(Strike, 6, attack => attack.WithNoAttackerAnim());
        var pose = new MoveState(Pose, _ => Task.CompletedTask, new SleepIntent());
        var choose = new ConditionalBranchState("CHECK_CAMERA");
        choose.AddState(pose, () => CameraFocusPower.InFrame(Creature));
        choose.AddState(strike, () => true);
        strike.FollowUpState = pose.FollowUpState = choose;
        return new MonsterMoveStateMachine([choose, strike, pose], choose);
    }

    internal async Task UpdateFocus(PlayerChoiceContext context)
    {
        if (!Creature.IsAlive) return;
        var inFrame = CameraFocusPower.InFrame(Creature);
        var move = inFrame ? Pose : Strike;
        if (NextMove.Id is Pose or Strike && NextMove.Id != move && MoveStateMachine?.States[move] is MoveState state)
            SetMoveImmediate(state, forceTransition: true);
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm(inFrame ? "Frozen_" : "");

        var current = Creature.GetPower<VulnerablePower>();
        if (_cameraStack != current) _cameraStack = null;
        if (!inFrame)
        {
            if (_cameraStack != null) await PowerCmd.Decrement(_cameraStack);
            _cameraStack = null;
            return;
        }
        if (_cameraStack != null || _lastExposure == CombatState.RoundNumber) return;
        _lastExposure = CombatState.RoundNumber;
        var prior = current?.Amount ?? 0;
        var applied = await PowerCmd.Apply<VulnerablePower>(context, Creature, 1, Creature, null);
        if (applied != null && applied.Amount > prior) _cameraStack = applied;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        // A normal duration tick or cleanse consumes the camera contribution first.
        if (power == _cameraStack && amount < 0) _cameraStack = null;
        return Task.CompletedTask;
    }
}
