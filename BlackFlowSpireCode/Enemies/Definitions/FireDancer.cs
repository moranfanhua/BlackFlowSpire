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
public sealed class FireDancer : HiddenPerformer
{
    public override string SourceEnemyId => "enemy_10033_cnvbsk";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FIRE_DANCER.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override int Burn => 350;
    protected override MoveState Counter() =>
        SingleTargetAttack("COUNTER_MOVE", () => 12, presentation: a => a.WithAttackerAnim("Attack", 0.4f));
}

public abstract class HiddenPerformer : BlackFlowSpireEnemyModel
{
    protected abstract int Burn { get; }
    protected abstract MoveState Counter();
    private bool _revealed;
    internal bool Concealed => !_revealed;
    protected virtual MoveState HiddenMove() => new("HIDE_MOVE", _ => Task.CompletedTask, new SleepIntent());

    public override bool ShouldAllowTargeting(Creature target) => target != Creature || _revealed ||
        !CombatState.Enemies.Any(e => e.IsAlive && e.Monster is not HiddenPerformer { Concealed: true });

    internal void Reveal()
    {
        if (_revealed || !Creature.IsAlive || MoveStateMachine?.States.GetValueOrDefault("COUNTER_MOVE") is not MoveState counter) return;
        _revealed = true;
        SetMoveImmediate(counter, forceTransition: true);
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combat)
    {
        if (side != CombatSide.Player || !Creature.IsAlive) return Task.CompletedTask;
        if (BattleDevices.Definitions.LakeSensor.Scan(combat)) return Task.CompletedTask;
        if (BloodDebtGauge.For(combat)?.Active == true) Reveal();
        else if (combat.Enemies.Where(c => c.IsAlive).All(c => c.Monster is HiddenPerformer { Concealed: true }) &&
            combat.Enemies.Where(c => c.IsAlive).MinBy(c => c.CombatId) == Creature) Reveal();
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hide = HiddenMove();
        var counter = Counter();
        hide.FollowUpState = hide;
        counter.FollowUpState = hide;
        return new MonsterMoveStateMachine([hide, counter], hide);
    }

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker != Creature) return;
        _revealed = false;
        foreach (var target in command.Results.SelectMany(h => h).Where(r => r.UnblockedDamage > 0)
                     .Select(r => r.Receiver).Distinct())
            await BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>(context, target, Burn, Creature);
    }
}
