using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class RagingBoar : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1309_mhboar_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.RAGING_BOAR.name");
    public override int MinInitialHp => 52;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override Task LeaveDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Remove<BoarChargePower>(actor.Creature);

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var charge = new MoveState("CHARGE_MOVE", _ =>
            PowerCmd.Apply<BoarChargePower>(new ThrowingPlayerChoiceContext(), actor.Creature,
                BoarChargePower.Threshold, actor.Creature, null), new BuffIntent());
        var rush = new TargetedAttack(actor, "RUSH_MOVE",
            () => actor.Creature.GetPower<BoarChargePower>() != null ? 17 : 8,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", 7f / 30f),
            afterSequence: () => PowerCmd.Remove<BoarChargePower>(actor.Creature));
        charge.FollowUpState = rush;
        rush.FollowUpState = charge;
        return new MonsterMoveStateMachine([charge, rush], charge);
    }
}
