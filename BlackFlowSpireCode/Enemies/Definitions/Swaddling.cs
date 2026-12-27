using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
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
public sealed class Swaddling : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10066_ftxjl_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SWADDLING.name");
    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<UnhinderedGrowthPower>(new ThrowingPlayerChoiceContext(), Creature, GrowthProgress.Limit, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var grow = new MoveState("GROW_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var ram = SingleTargetAttack("RAM_MOVE", () => 8,
            presentation: attack => attack.WithAttackerAnim("Attack", 18f / 30f));
        grow.FollowUpState = ram;
        ram.FollowUpState = ram;
        return new MonsterMoveStateMachine([grow, ram], grow);
    }
}
