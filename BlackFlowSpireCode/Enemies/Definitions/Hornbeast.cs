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
public sealed class Hornbeast : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1303_mhshep";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HORNBEAST.name");
    public override int MinInitialHp => 24;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal const string Ram = "RAM_MOVE";

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<HerdRestPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var rest = new MoveState("REST_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var ram = SingleTargetAttack(Ram, () => 8, presentation: attack => attack.WithAttackerAnim("Attack", 11f / 30f));
        rest.FollowUpState = rest;
        ram.FollowUpState = ram;
        return new MonsterMoveStateMachine([rest, ram], rest);
    }
}
