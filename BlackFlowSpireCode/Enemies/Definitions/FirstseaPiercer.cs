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
public sealed class FirstseaPiercer : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1153_dsexcu";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FIRSTSEA_PIERCER.name");
    public override int MinInitialHp => 40;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private uint? _locked;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var aim = new MoveState("AIM_MOVE", async _ =>
        {
            var target = CombatState.PlayerCreatures.Where(c => c.IsHittable)
                .OrderBy(c => (decimal)c.CurrentHp / c.MaxHp).ThenBy(c => c.CombatId).FirstOrDefault();
            _locked = target?.CombatId;
            if (target != null)
                await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), target, 1, Creature, null);
        }, new DebuffIntent());
        var pierce = new TargetedAttack(this, "PIERCE_MOVE", () => 12, BlackFlowSpireEnemyTargetRule.LowestHealthPlayer,
            1, a => a.WithAttackerAnim("Attack", 0.4f), fixedTarget: () => _locked);
        aim.FollowUpState = pierce;
        pierce.FollowUpState = aim;
        return new MonsterMoveStateMachine([aim, pierce], aim);
    }
}
