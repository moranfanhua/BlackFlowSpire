using BlackFlowSpire.BattleEnvironments.Definitions;
using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class StreetAstrologer : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1350_mgcshp";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STREET_ASTROLOGER.name");
    public override int MinInitialHp => 35;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bolt = SingleTargetAttack("BOLT_MOVE", () => 9, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var stars = MultiTargetAttack("STARS_MOVE", () => 9, 3, a => a.WithAttackerAnim("Attack", 0.4f));
        var steam = new ConditionalBranchState("STEAM");
        steam.AddState(stars, () => MagentaSteam.IsActive(CombatState));
        steam.AddState(bolt, () => true);
        bolt.FollowUpState = stars.FollowUpState = steam;
        return new MonsterMoveStateMachine([steam, bolt, stars], steam);
    }
}
