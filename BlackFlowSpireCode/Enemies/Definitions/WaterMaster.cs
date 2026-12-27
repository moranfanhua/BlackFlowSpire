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
public sealed class WaterMaster : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10116_ymgtop_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WATER_MASTER.name");
    public override int MinInitialHp => 60;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal bool DeflectsDestiny => Creature.IsAlive && NextMove.Id == "SPIN_MOVE";

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<OffBalancePower>(new ThrowingPlayerChoiceContext(), Creature, OffBalancePower.Threshold, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spin = new MoveState("SPIN_MOVE", _ => DamageCmd.Attack(5).WithHitCount(2).FromMonster(this)
            .WithAttackerAnim("Attack", 16f / 30f).Execute(null), new MultiAttackIntent(5, 2));
        spin.FollowUpState = spin;
        return new MonsterMoveStateMachine([spin], spin);
    }
}
