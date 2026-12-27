using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class Glutton : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10228_agball_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GLUTTON.name");
    public override int MinInitialHp => 82;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<OffBalancePower>(new ThrowingPlayerChoiceContext(), Creature, OffBalancePower.Threshold, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var stomp = SingleTargetAttack("STOMP_MOVE", () => 14, presentation: a => a.WithAttackerAnim("Attack", 13f / 30f));
        var pounce = SingleTargetAttack("POUNCE_MOVE", () => 18, presentation: a => a.WithAttackerAnim("Attack", 13f / 30f));
        stomp.FollowUpState = pounce;
        pounce.FollowUpState = stomp;
        return new MonsterMoveStateMachine([stomp, pounce], stomp);
    }
}
