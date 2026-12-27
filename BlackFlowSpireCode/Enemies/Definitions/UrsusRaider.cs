using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class UrsusRaider : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1111_ucommd";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.URSUS_RAIDER.name");
    public override int MinInitialHp => 58;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 27f / 30f;

    private uint? CivilianTarget() => CombatState.Enemies.Where(HollowPlant.IsCivilian)
        .Select(enemy => enemy.CombatId).Min();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var rush = SingleTargetAttack("RUSH_MOVE", () => 12,
            presentation: attack => attack.WithAttackerAnim("Attack_01", 17f / 30f));
        var shot = SingleTargetAttack("SHOT_MOVE", () => 9,
            presentation: attack => attack.WithAttackerAnim("Attack_02", 18f / 30f));
        var snipe = new TargetedAttack(this, "CIVILIAN_SHOT_MOVE", () => 6,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack_02", 18f / 30f), fixedTarget: CivilianTarget);

        ConditionalBranchState Choose(string id, MoveState fallback)
        {
            var branch = new ConditionalBranchState(id);
            branch.AddState(snipe, () => CivilianTarget().HasValue);
            branch.AddState(fallback, () => true);
            return branch;
        }

        var beforeRush = Choose("CHECK_RUSH", rush);
        var beforeShot = Choose("CHECK_SHOT", shot);
        rush.FollowUpState = beforeShot;
        shot.FollowUpState = snipe.FollowUpState = beforeRush;
        return new MonsterMoveStateMachine([beforeRush, beforeShot, rush, shot, snipe], beforeRush);
    }
}
