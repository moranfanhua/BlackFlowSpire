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
public sealed class CrystalBeetle : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_7027_xbbtl";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.CRYSTAL_BEETLE.name");
    public override int MinInitialHp => 76;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private int _recharge;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<CrystalShellPower>(new ThrowingPlayerChoiceContext(), Creature, 8, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slam = SingleTargetAttack("SLAM_MOVE", () => 12, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var sweep = AllTargetAttack("SWEEP_MOVE", 12, a => a.WithAttackerAnim("Attack", 0.4f));
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null),
            new DefendIntent());
        var choose = new ConditionalBranchState("CRACKED");
        choose.AddState(sweep, () => Creature.CurrentHp * 2 <= Creature.MaxHp);
        choose.AddState(slam, () => true);
        slam.FollowUpState = sweep.FollowUpState = guard;
        guard.FollowUpState = choose;
        return new MonsterMoveStateMachine([slam, sweep, guard, choose], slam);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || !Creature.IsAlive || Creature.HasPower<CrystalShellPower>()) return;
        if (++_recharge < 2) return;
        _recharge = 0;
        await PowerCmd.Apply<CrystalShellPower>(context, Creature, 4, Creature, null);
    }
}
