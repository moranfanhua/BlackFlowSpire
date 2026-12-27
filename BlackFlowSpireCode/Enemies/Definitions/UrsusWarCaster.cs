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
public sealed class UrsusWarCaster : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10210_muwiz";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.URSUS_WAR_CASTER.name");
    public override int MinInitialHp => 65;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() => CreatureCmd.GainBlock(Creature, 18, ValueProp.Unpowered, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hex = AdjacentSplashAttack("HEX_MOVE", () => 13, () => 6, a => a.WithAttackerAnim("Attack", 19f / 30f));
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 14, ValueProp.Unpowered, null),
            new DefendIntent());
        var burst = AllTargetAttack("BURST_MOVE", 10, a => a.WithAttackerAnim("Skill", 16f / 30f));
        hex.FollowUpState = guard;
        guard.FollowUpState = burst;
        burst.FollowUpState = hex;
        return new MonsterMoveStateMachine([hex, guard, burst], hex);
    }
}
