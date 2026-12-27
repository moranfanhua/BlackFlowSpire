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
public sealed class RockCrab : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1016_diaman";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ROCK_CRAB.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 36f / 30f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<HardCarapacePower>(new ThrowingPlayerChoiceContext(), Creature, 3, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var claw = SingleTargetAttack("CLAW_MOVE", () => 7,
            presentation: attack => attack.WithAttackerAnim("Attack", 12f / 30f));
        claw.FollowUpState = claw;
        return new MonsterMoveStateMachine([claw], claw);
    }
}
