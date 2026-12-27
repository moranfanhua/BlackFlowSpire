using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class MassProducedRoadroller : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1330_cbrush";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MASS_PRODUCED_ROADROLLER.name");
    public override int MinInitialHp => 65;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 26f / 30f;

    private bool _primaryFullyBlocked;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var accelerate = new MoveState("ACCELERATE_MOVE", _ =>
        {
            (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Rush_");
            return Task.CompletedTask;
        }, new AccelerateIntent());
        var crush = new TargetedAttack(this, "CRUSH_MOVE", () => 16, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", 32f / 30f), splashDamage: () => 6)
        {
            BeforeSequence = () =>
            {
                _primaryFullyBlocked = false;
                (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("");
                return Task.CompletedTask;
            }
        };
        var stall = new MoveState("STALL_MOVE", _ => Task.CompletedTask, new StunIntent());
        var check = new ConditionalBranchState("CHECK_BLOCK");
        check.AddState(stall, () => _primaryFullyBlocked);
        check.AddState(accelerate, () => true);
        accelerate.FollowUpState = crush;
        crush.FollowUpState = check;
        stall.FollowUpState = accelerate;
        return new MonsterMoveStateMachine([accelerate, crush, check, stall], accelerate);
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker == Creature && IsPerformingMove && command.SingleTarget is { } primary)
            _primaryFullyBlocked = command.Results.SelectMany(hit => hit)
                .Any(result => result.Receiver == primary && result.WasFullyBlocked);
        return Task.CompletedTask;
    }

    private sealed class AccelerateIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.MASS_PRODUCED_ROADROLLER.accelerate");
    }
}
