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
public sealed class Zaaro : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1535_wlfmster";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ZAARO.name");
    public override int MinInitialHp => 210;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal bool Armored { get; private set; } = true;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        Armored && target == Creature && props.IsPoweredAttack() ? -Math.Clamp(amount, 0, 3) : 0;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Creature && Armored && creature.IsAlive && creature.CurrentHp * 2 <= creature.MaxHp)
        {
            Armored = false;
            (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("B_", "Reborn");
            SetMoveImmediate((MoveState)MoveStateMachine!.States["REND_MOVE"], forceTransition: true);
        }
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 14, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var rend = SingleTargetAttack("REND_MOVE", () => 8, hits: 3, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var terror = AllTargetAttack("TERROR_MOVE", 10, a => a.WithAttackerAnim("Attack", 0.4f), additionalIntents: [new DebuffIntent()]);
        var roar = AllTargetAttack("ROAR_MOVE", 16, a => a.WithAttackerAnim("Attack", 0.4f));
        bite.FollowUpState = terror;
        terror.FollowUpState = bite;
        rend.FollowUpState = roar;
        roar.FollowUpState = rend;
        return new MonsterMoveStateMachine([bite, terror, rend, roar], bite);
    }

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker != Creature) return;
        BloodDebtGauge.For(CombatState)?.Add(1);
        if (NextMove.Id != "TERROR_MOVE") return;
        foreach (var victim in command.Results.SelectMany(h => h).Select(r => r.Receiver).Where(c => c.IsAlive).Distinct())
            await PowerCmd.Apply<PoisonPower>(context, victim, 2, Creature, null);
    }
}
