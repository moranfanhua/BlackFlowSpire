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
public sealed class R11aAssaultArmor : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1256_lyacpa_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.R11A_ASSAULT_ARMOR.name");
    public override int MinInitialHp => 128;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 35f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState Barrage(string id) => MultiTargetAttack(id, () => 14, 4, a => a.WithAttackerAnim("Attack", 25f / 30f));
        var first = Barrage("FIRST_MOVE");
        var second = Barrage("SECOND_MOVE");
        var punch = SingleTargetAttack("PUNCH_MOVE", () => 28, presentation: a => a.WithAttackerAnim("Attack_2", 25f / 30f));
        var guard = new TargetedAttack(this, "GUARD_MOVE", () => 12, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 25f / 30f), additionalIntents: [new DefendIntent()])
        {
            BeforeSequence = () => CreatureCmd.GainBlock(Creature, 18, ValueProp.Unpowered, null)
        };
        first.FollowUpState = second;
        second.FollowUpState = guard.FollowUpState = punch;
        punch.FollowUpState = guard;
        return new MonsterMoveStateMachine([first, second, punch, guard], first);
    }
}
