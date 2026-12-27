using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class OveractingChild : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10221_agporc_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.OVERACTING_CHILD.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<OffBalancePower>(new ThrowingPlayerChoiceContext(), Creature, OffBalancePower.Threshold, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var guard = new TargetedAttack(this, "GUARD_MOVE", () => 7, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 16f / 30f),
            afterSequence: () => Creature.IsAlive && Creature.HasPower<OffBalancePower>()
                ? CreatureCmd.GainBlock(Creature, 10, ValueProp.Unpowered, null) : Task.CompletedTask,
            additionalIntents: [new DefendIntent()]);
        var jab = SingleTargetAttack("JAB_MOVE", () => 7, presentation: a => a.WithAttackerAnim("Attack", 16f / 30f));
        var smash = SingleTargetAttack("SMASH_MOVE", () => 11, presentation: a => a.WithAttackerAnim("Attack", 16f / 30f));
        var choose = new ConditionalBranchState("CHECK_GUARD");
        choose.AddState(guard, () => Creature.HasPower<OffBalancePower>());
        choose.AddState(jab, () => true);
        guard.FollowUpState = jab.FollowUpState = smash;
        smash.FollowUpState = choose;
        return new MonsterMoveStateMachine([guard, jab, smash, choose], guard);
    }
}
