using BlackFlowSpire.Abstract.Combat;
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
public sealed class GuerrillaHeraldLeader : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1080_sotidp_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GUERRILLA_HERALD_LEADER.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 36f / 30f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<HeraldAuraPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var horn = new MoveState("HORN_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null),
            new DefendIntent());
        var strike = SingleTargetAttack("STRIKE_MOVE", () => 7, presentation: a => a.WithAttackerAnim("Attack", 12f / 30f));
        horn.FollowUpState = strike;
        strike.FollowUpState = horn;
        return new MonsterMoveStateMachine([horn, strike], horn);
    }
}
