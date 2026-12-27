using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class DublinnShadowbladeElite : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1175_dushdo_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.DUBLINN_SHADOWBLADE_ELITE.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const string Stab = "STAB_MOVE";
    private const string DoubleStab = "DOUBLE_STAB_MOVE";
    private bool GuardAlive => CombatState.Enemies.Any(c => c.IsAlive && c.Monster is DublinnGuardElite);
    internal bool Hidden { get; private set; }
    private uint? _announcedTarget;

    public override bool ShouldAllowTargeting(Creature target) => target != Creature || !Hidden;

    internal void SetHidden(bool hidden)
    {
        Hidden = hidden;
        if (Creature.GetCreatureNode()?.Visuals.Body is EnemyBody body)
            body.Modulate = new Color(body.Modulate, hidden ? 0.35f : 1f);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hide = new MoveState("HIDE_MOVE", _ =>
        {
            _announcedTarget = null;
            SetHidden(true);
            HeavyCrossbowHunter.RevealIfAlone(CombatState);
            return Task.CompletedTask;
        }, new HideIntent());
        TargetedAttack Backstab(string id, int damage, int hits) =>
            new(this, id, () => damage, BlackFlowSpireEnemyTargetRule.RandomPlayer, hits,
                attack => attack.WithAttackerAnim("Attack", 17f / 30f))
            {
                PriorityTarget = () => _announcedTarget is uint target ? CombatState.GetCreature(target) : null,
                BeforeSequence = () =>
                {
                    SetHidden(false);
                    return Task.CompletedTask;
                }
            };
        var single = Backstab(Stab, 12, 1);
        var combo = Backstab(DoubleStab, 7, 2);
        var choose = new ConditionalBranchState("CHECK_GUARD");
        choose.AddState(combo, () => GuardAlive);
        choose.AddState(single, () => true);
        hide.FollowUpState = choose;
        single.FollowUpState = combo.FollowUpState = hide;
        return new MonsterMoveStateMachine([hide, choose, single, combo], hide);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (Hidden && creature == Creature && delta < 0) SetHidden(false);
        return Task.CompletedTask;
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || !Creature.IsAlive || creature.Side != Creature.Side) return Task.CompletedTask;
        if (Hidden) HeavyCrossbowHunter.RevealIfAlone(CombatState);
        if (creature.Monster is DublinnGuardElite && !GuardAlive && !IsPerformingMove &&
            NextMove.Id == DoubleStab && MoveStateMachine?.States[Stab] is MoveState single)
        {
            _announcedTarget = NextMove.Intents.OfType<ILockedIntent>().First().LockedTarget?.CombatId;
            SetMoveImmediate(single, forceTransition: true);
        }
        return Task.CompletedTask;
    }

    private sealed class HideIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.DUBLINN_SHADOWBLADE_ELITE.hide");
    }
}
