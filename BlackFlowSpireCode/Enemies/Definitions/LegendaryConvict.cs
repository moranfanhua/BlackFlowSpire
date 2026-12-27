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
public sealed class LegendaryConvict : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1121_lifbos_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.LEGENDARY_CONVICT.name");
    public override int MinInitialHp => 92;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private int _punches;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 16, ValueProp.Unpowered, null),
            new DefendIntent());
        var punch = new TargetedAttack(this, "PUNCH_MOVE", () => 15, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 1f), afterSequence: () =>
            {
                if (++_punches == 2)
                    foreach (var ally in CombatState.Enemies.OrderBy(c => c.CombatId))
                        if (ally.Monster is DangerousCasterPrisoner prisoner) prisoner.Release();
                return Task.CompletedTask;
            });
        var furious = SingleTargetAttack("FURY_MOVE", () => 18, presentation: a => a.WithAttackerAnim("Attack", 1f));
        var check = new ConditionalBranchState("CHECK_FURY");
        check.AddState(furious, () => _punches >= 2);
        check.AddState(guard, () => true);
        guard.FollowUpState = punch;
        punch.FollowUpState = check;
        furious.FollowUpState = furious;
        return new MonsterMoveStateMachine([guard, punch, check, furious], guard);
    }
}
