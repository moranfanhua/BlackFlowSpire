using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Cards;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.BattleEnvironments.Definitions;
using BlackFlowSpire.Abstract.Combat;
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
        check.AddState(volley, () => CombatState.Enemies.Any(c => c.IsAlive && c.Monster is StreetOperator));
        check.AddState(shot, () => true);
        shot.FollowUpState = volley.FollowUpState = check;
        return new MonsterMoveStateMachine([shot, volley, check], check);
    }
}
