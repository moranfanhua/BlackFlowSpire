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
public sealed class RoaringEliteKnight : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1101_plkght_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ROARING_ELITE_KNIGHT.name");
    public override int MinInitialHp => 66;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 35f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState Guard(string id) => new(id, _ => CreatureCmd.GainBlock(Creature, 16, ValueProp.Unpowered, null),
            new DefendIntent());
        var first = Guard("GUARD_MOVE");
        var second = Guard("BRACE_MOVE");
        var rush = SingleTargetAttack("RUSH_MOVE", () => 13, presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        var flurry = SingleTargetAttack("FLURRY_MOVE", () => 7, hits: 2,
            presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        first.FollowUpState = second;
        second.FollowUpState = flurry.FollowUpState = rush;
        rush.FollowUpState = flurry;
        return new MonsterMoveStateMachine([first, second, rush, flurry], first);
    }
}
