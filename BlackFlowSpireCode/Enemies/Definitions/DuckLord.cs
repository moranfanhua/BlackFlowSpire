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
public sealed class DuckLord : ElusivePrize
{
    public override string SourceEnemyId => "enemy_2001_duckmi";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.DUCK_LORD.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _startled;

    public override Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!_startled && target == Creature && Creature.IsAlive && NextMove.Id == "LOOK_MOVE")
        {
            _startled = true;
            SetMoveImmediate((MoveState)MoveStateMachine!.States["WARN_MOVE"], forceTransition: true);
        }
        return Task.CompletedTask;
    }

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var look = new MoveState("LOOK_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var warn = new MoveState("WARN_MOVE", _ => Task.CompletedTask, new EscapeIntent());
        var leave = Leave(actor);
        look.FollowUpState = warn;
        warn.FollowUpState = leave;
        leave.FollowUpState = look;
        return new MonsterMoveStateMachine([look, warn, leave], look);
    }
}
