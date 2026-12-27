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
public sealed class Dolly : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1545_shpkg";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.DOLLY.name");
    public override int MinInitialHp => 180;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private int _recharge;

    public override Task AfterAddedToRoom() => RestoreBarrier();

    private Task RestoreBarrier() =>
        PowerCmd.Apply<FleeceBarrierPower>(new ThrowingPlayerChoiceContext(), Creature, 24, Creature, null);

    internal async Task BreakFleece(int damage)
    {
        if (!Creature.IsAlive || Creature.GetPower<FleeceBarrierPower>() is not { } barrier) return;
        int amount = Math.Min(damage, barrier.Amount);
        bool broken = amount == barrier.Amount;
        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), barrier, -amount, Creature, null);
        if (!broken || !Creature.IsAlive) return;
        _recharge = 3;
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Ground_", "Fall");
        SetMoveImmediate((MoveState)MoveStateMachine!.States["GROUNDED_MOVE"], forceTransition: true);
    }

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker == Creature && Creature.IsAlive && _recharge > 0 && --_recharge == 0)
            await RestoreBarrier();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var grounded = new MoveState("GROUNDED_MOVE", _ =>
        {
            (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("", "Rise");
            return Task.CompletedTask;
        }, new StunIntent());
        var storm = AllTargetAttack("STORM_MOVE", 12, a => a.WithAttackerAnim("Attack", 0.4f));
        var ram = SingleTargetAttack("RAM_MOVE", () => 18, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        grounded.FollowUpState = ram.FollowUpState = storm;
        storm.FollowUpState = ram;
        return new MonsterMoveStateMachine([grounded, storm, ram], storm);
    }
}
