using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class IntuitiveDesigner : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10097_crshd_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.INTUITIVE_DESIGNER.name");
    public override int MinInitialHp => 48;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const string Front = "FRONT_MOVE";
    internal int Reduction => NextMove.Id == Front && !CameraFocusPower.InFrame(Creature) ? 6 : 0;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<CameraFocusPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var front = SingleTargetAttack(Front, () => 10,
            presentation: attack => attack.WithAttackerAnim("Advance", 25f / 30f));
        var turn = SingleTargetAttack("TURN_MOVE", () => 7,
            presentation: attack => attack.WithAttackerAnim("Turn", 27f / 30f));
        front.FollowUpState = turn;
        turn.FollowUpState = front;
        return new MonsterMoveStateMachine([front, turn], front);
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Creature && props.IsPoweredAttack() ? -Math.Clamp(amount, 0, Reduction) : 0;
}
