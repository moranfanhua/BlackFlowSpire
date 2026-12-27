using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FitnessOperator : StreetOperator
{
    public override string SourceEnemyId => "enemy_1345_tplamb_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FITNESS_OPERATOR.name");
    public override int MinInitialHp => 50;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var punch = SingleTargetAttack("PUNCH_MOVE", () => 6, hits: 2, presentation: attack =>
        {
            EnemyVisuals.Attack(attack, WoolVisuals.Directory, 16, "Slap");
            attack.OnlyPlayAnimOnce();
        });
        var cover = new MoveState("COVER_MOVE", _ =>
            CreatureCmd.GainBlock(StreetPilot.PartnerOf(Creature) ?? Pilot ?? Creature, 10, ValueProp.Unpowered, null),
            new DefendIntent());
        punch.FollowUpState = cover;
        cover.FollowUpState = punch;
        return new MonsterMoveStateMachine([punch, cover], punch);
    }
}
