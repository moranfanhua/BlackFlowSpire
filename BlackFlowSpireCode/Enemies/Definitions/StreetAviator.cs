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
public sealed class StreetAviator : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1347_fyshp";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STREET_AVIATOR.name");
    public override int MinInitialHp => 27;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shot = SingleTargetAttack("SHOT_MOVE", () => 7, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var volley = SingleTargetAttack("VOLLEY_MOVE", () => 5, hits: 2, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var check = new ConditionalBranchState("FIND_OPERATOR");
        // 闹乐没有街头作战员。保留其他编成中与作战员及其变体的齐射联动。
        check.AddState(volley, () => CombatState.Enemies.Any(c => c.IsAlive && c.Monster is StreetOperator));
        check.AddState(shot, () => true);
        shot.FollowUpState = volley.FollowUpState = check;
        return new MonsterMoveStateMachine([shot, volley, check], check);
    }
}
