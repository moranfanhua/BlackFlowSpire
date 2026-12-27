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
public sealed class Woodsplitter : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_2046_smwar";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WOODSPLITTER.name");
    public override int MinInitialHp => 46;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 20f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var chop = SingleTargetAttack("CHOP_MOVE", () => 11, presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        var split = new TargetedAttack(this, "SPLIT_MOVE", () => 15, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Split", 14f / 30f), afterSequence: () => Creature.IsAlive
                ? CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Creature, 4,
                    ValueProp.Unpowered | ValueProp.Unblockable, null, null)
                : Task.CompletedTask);
        chop.FollowUpState = split;
        split.FollowUpState = chop;
        return new MonsterMoveStateMachine([chop, split], chop);
    }
}
