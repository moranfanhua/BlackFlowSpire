using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class Pompeii : BlackFlowSpireEnemyModel
{
    private const string DoubleSpray = "DOUBLE_SPRAY_MOVE";
    private const string Eruption = "ERUPTION_MOVE";
    internal bool Boiling { get; private set; }

    public override string SourceEnemyId => "enemy_1050_lslime";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.POMPEII.name");
    public override int MinInitialHp => 96;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<BoilingMagmaPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Animate(AttackCommand attack) => attack.WithAttackerAnim("Attack", 32f / 30f);
        var first = AllTargetAttack("FIRST_SPRAY_MOVE", 7, Animate);
        var second = AllTargetAttack("SECOND_SPRAY_MOVE", 7, Animate);
        var barrage = new MoveState(DoubleSpray, _ =>
        {
            var attack = DamageCmd.Attack(7).WithHitCount(2).FromMonster(this);
            Animate(attack);
            return attack.Execute(null);
        }, new MultiAttackIntent(7, 2));
        var eruption = AllTargetAttack(Eruption, 18, attack =>
        {
            Animate(attack);
            attack.AfterAttackerAnim(() =>
            {
                if (Creature.GetCreatureNode() != null)
                    NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(NFireSmokePuffVfx.Create(Creature));
                return Task.CompletedTask;
            });
        });

        // Retaliation may cross the threshold while a spray or eruption is still resolving.
        ConditionalBranchState Next(string id, MoveState normal)
        {
            var phase = new ConditionalBranchState(id);
            phase.AddState(barrage, () => Boiling);
            phase.AddState(normal, () => true);
            return phase;
        }
        var afterFirst = Next("AFTER_FIRST", second);
        var afterSecond = Next("AFTER_SECOND", eruption);
        var afterEruption = Next("AFTER_ERUPTION", first);
        first.FollowUpState = afterFirst;
        second.FollowUpState = afterSecond;
        eruption.FollowUpState = afterEruption;
        barrage.FollowUpState = eruption;
        return new MonsterMoveStateMachine([first, second, barrage, eruption, afterFirst, afterSecond, afterEruption], first);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Creature || delta >= 0 || !Creature.IsAlive || Boiling ||
            Creature.CurrentHp > Creature.MaxHp / 2) return Task.CompletedTask;
        Boiling = true;
        if (!IsPerformingMove && MoveStateMachine?.States[DoubleSpray] is MoveState barrage)
            SetMoveImmediate(barrage, forceTransition: true);
        return Task.CompletedTask;
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove || NextMove.Id == Eruption) return;
        foreach (var target in command.Results.SelectMany(hit => hit)
                     .Where(r => r.UnblockedDamage > 0 && r.Receiver.IsAlive).Select(r => r.Receiver).Distinct())
            await LavaBurnPower.Refresh(choiceContext, target, Creature);
    }
}
