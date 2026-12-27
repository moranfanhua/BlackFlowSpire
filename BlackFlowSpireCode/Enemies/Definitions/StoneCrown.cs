using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class StoneCrown : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1307_mhrhcr_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STONE_CROWN.name");
    public override int MinInitialHp => 58;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() => RaiseCrown();

    private Task RaiseCrown() =>
        PowerCmd.Apply<CrownGuardPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var ram = new TargetedAttack(this, "RAM_MOVE", () => 12, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", 15f / 30f),
            afterSequence: () => PowerCmd.Remove<CrownGuardPower>(Creature));
        var turn = new MoveState("TURN_MOVE", async _ =>
        {
            await CreatureCmd.GainBlock(Creature, 6, ValueProp.Unpowered, null);
            if (Creature.IsAlive) await RaiseCrown();
        }, new DefendIntent(), new BuffIntent());
        ram.FollowUpState = turn;
        turn.FollowUpState = ram;
        return new MonsterMoveStateMachine([ram, turn], ram);
    }
}
