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
public sealed class EliteFamilyArcher : BlackFlowSpireEnemyModel, IBattleGaugeIntent
{
    public override string SourceEnemyId => "enemy_1278_sgbow_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ELITE_FAMILY_ARCHER.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    string IBattleGaugeIntent.GaugeId => BloodDebtGauge.GaugeId;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shoot = SingleTargetAttack("SHOOT_MOVE", () => 10, presentation: attack =>
        {
            attack.WithAttackerAnim("Attack", 0.35f);
            if (BloodDebtGauge.For(CombatState)?.Active == true && attack.SingleTarget is { } target)
                attack.BeforeDamage(() => CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), target, Math.Min(6, target.Block), Creature));
        });
        shoot.FollowUpState = shoot;
        return new MonsterMoveStateMachine([shoot], shoot);
    }
}
