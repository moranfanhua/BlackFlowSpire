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
public sealed class Gopnik : ElusivePrize
{
    public override string SourceEnemyId => "enemy_2002_bearmi";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GOPNIK.name");
    public override int MinInitialHp => 68;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var punch = actor.SingleTargetAttack("PUNCH_MOVE", () => 9, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var charge = new MoveState("CHARGE_MOVE", _ => Task.CompletedTask, new BuffIntent());
        var smash = actor.SingleTargetAttack("SMASH_MOVE", () => 20, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var leave = Leave(actor);
        punch.FollowUpState = charge;
        charge.FollowUpState = smash;
        smash.FollowUpState = leave;
        leave.FollowUpState = punch;
        return new MonsterMoveStateMachine([punch, charge, smash, leave], punch);
    }
}
