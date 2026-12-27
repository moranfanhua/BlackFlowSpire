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
public sealed class NamelessEliteKnight : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1099_nbkght_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.NAMELESS_ELITE_KNIGHT.name");
    public override int MinInitialHp => 45;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var cut = actor.SingleTargetAttack("CUT_MOVE", () => 10, presentation: a => a.WithAttackerAnim("Attack", 13f / 30f));
        var parry = new TargetedAttack(actor, "PARRY_MOVE", () => 8, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 13f / 30f), additionalIntents: [new DefendIntent()])
        {
            BeforeSequence = () => CreatureCmd.GainBlock(actor.Creature, 8, ValueProp.Unpowered, null)
        };
        cut.FollowUpState = parry;
        parry.FollowUpState = cut;
        return new MonsterMoveStateMachine([cut, parry], cut);
    }
}
