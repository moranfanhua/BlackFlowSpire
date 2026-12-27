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
public sealed class IridescentSpawn : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1439_dslntf_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.IRIDESCENT_SPAWN.name");
    public override int MinInitialHp => 64;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private int _waits;
    private bool _awake;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (!_awake && creature == Creature && delta < 0 && creature.IsAlive)
        {
            _awake = true;
            if (NextMove.Id == "WAIT_MOVE")
                SetMoveImmediate((MoveState)MoveStateMachine!.States["SURGE_MOVE"], forceTransition: true);
        }
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wait = new MoveState("WAIT_MOVE", _ =>
        {
            _awake = ++_waits >= 2;
            return Task.CompletedTask;
        }, new SleepIntent());
        var surge = AllTargetAttack("SURGE_MOVE", 10, a => a.WithAttackerAnim("Attack", 0.4f));
        var flood = AllTargetAttack("FLOOD_MOVE", 12, a => a.WithAttackerAnim("Attack", 0.4f));
        var check = new ConditionalBranchState("WAKE");
        check.AddState(surge, () => _awake);
        check.AddState(wait, () => true);
        wait.FollowUpState = check;
        surge.FollowUpState = flood;
        flood.FollowUpState = surge;
        return new MonsterMoveStateMachine([wait, check, surge, flood], wait);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        foreach (var target in command.Results.SelectMany(hit => hit)
                     .Where(r => r.UnblockedDamage > 0).Select(r => r.Receiver).Distinct())
            await BlackFlowSpireElementalInjuryPower.Inflict<NervousInjuryPower>(choiceContext, target, 1, Creature);
        if (Creature.IsAlive && IridescentPredator.Consume(CombatState))
            await CreatureCmd.Damage(choiceContext, Creature, 5, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
    }
}
