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
public sealed class RabidHoundPro : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1000_gopro_3";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.RABID_HOUND_PRO.name");
    public override int MinInitialHp => 40;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 20f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 6, hits: 2,
            presentation: a => a.WithAttackerAnim("Attack", 0.6f));
        var pounce = new TargetedAttack(this, "POUNCE_MOVE", () => 16, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 0.6f), afterSequence: () => Creature.IsAlive
                ? CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Creature, 4,
                    ValueProp.Unpowered | ValueProp.Unblockable, null, null)
                : Task.CompletedTask);
        bite.FollowUpState = pounce;
        pounce.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite, pounce], bite);
    }
}
