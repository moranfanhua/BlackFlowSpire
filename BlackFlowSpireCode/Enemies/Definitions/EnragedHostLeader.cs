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
public sealed class EnragedHostLeader : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1062_rager_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ENRAGED_HOST_LEADER.name");
    public override int MinInitialHp => 55;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var cleave = new TargetedAttack(this, "CLEAVE_MOVE", () => 17, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 20f / 30f), afterSequence: () => Creature.IsAlive
                ? CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Creature, 9,
                    ValueProp.Unpowered | ValueProp.Unblockable, null, null)
                : Task.CompletedTask);
        cleave.FollowUpState = cleave;
        return new MonsterMoveStateMachine([cleave], cleave);
    }
}
