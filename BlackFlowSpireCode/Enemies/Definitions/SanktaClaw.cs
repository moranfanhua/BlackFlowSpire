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
public sealed class SanktaClaw : SanktaBeast
{
    public override string SourceEnemyId => "enemy_10086_hltigr";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SANKTA_CLAW.name");
    public override int MinInitialHp => 62;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override bool Flies => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var claw = SingleTargetAttack("CLAW_MOVE", () => 6, hits: 2,
            presentation: a => a.WithAttackerAnim("Attack", 0.5f));
        var guard = new TargetedAttack(this, "GUARD_MOVE", () => 8, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 0.5f), additionalIntents: [new DefendIntent()])
        {
            BeforeSequence = () => CreatureCmd.GainBlock(Creature, 12, ValueProp.Unpowered, null)
        };
        claw.FollowUpState = guard;
        guard.FollowUpState = claw;
        return new MonsterMoveStateMachine([claw, guard], claw);
    }
}
