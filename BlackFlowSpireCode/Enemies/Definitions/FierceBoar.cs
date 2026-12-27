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
public sealed class FierceBoar : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1309_mhboar";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FIERCE_BOAR.name");
    public override int MinInitialHp => 44;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var charge = new MoveState("CHARGE_MOVE", _ => Task.CompletedTask, new BuffIntent());
        var rush = SingleTargetAttack("RUSH_MOVE", () => 15, presentation: a => a.WithAttackerAnim("Attack", 7f / 30f));
        charge.FollowUpState = rush;
        rush.FollowUpState = charge;
        return new MonsterMoveStateMachine([charge, rush], charge);
    }

    public override Task AfterAttack(PlayerChoiceContext context, AttackCommand command) =>
        command.Attacker == Creature && IsPerformingMove && Creature.IsAlive && FullyBlocked(command)
            ? CreatureCmd.Damage(context, Creature, 8, ValueProp.Unpowered | ValueProp.Unblockable, null, null)
            : Task.CompletedTask;
}
