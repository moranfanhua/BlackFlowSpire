using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Cards;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.BattleEnvironments.Definitions;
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
