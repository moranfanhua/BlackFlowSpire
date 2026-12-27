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
public sealed class Saltfin : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10046_pshark_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SALTFIN.name");
    public override int MinInitialHp => 60;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal bool InSaltDesert { get; set; }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var tail = AdjacentSplashAttack("TAIL_MOVE", () => InSaltDesert ? 16 : 12, () => 6,
            a => a.WithAttackerAnim("Attack", 41f / 30f));
        var burrow = new MoveState("BURROW_MOVE", _ => CreatureCmd.GainBlock(Creature, 10, ValueProp.Unpowered, null),
            new DefendIntent());
        tail.FollowUpState = burrow;
        burrow.FollowUpState = tail;
        return new MonsterMoveStateMachine([tail, burrow], tail);
    }
}
