using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Combat;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Enemies.Definitions;
using Godot;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class BeastRagePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<EnragePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<EnragePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.BEAST_RAGE.title");
    private sealed class Data
    {
        internal readonly BeastCycle Cycle = new();
        internal readonly Dictionary<Creature, int> Damage = [];
        internal Creature? Attacker;
        internal ColorRect? Bar;
    }

    protected override object InitInternalData() => new Data();
    private Data State => GetInternalData<Data>();
    internal BeastPhase Phase => State.Cycle.Phase;
    internal bool SecondForm => Phase is BeastPhase.Extreme or BeastPhase.Calm;
    internal Creature? Retaliation => State.Attacker;
    internal Creature? TopAttacker => CombatState.PlayerCreatures.Where(c => c.IsHittable)
        .OrderByDescending(c => State.Damage.GetValueOrDefault(c)).ThenBy(c => c.CombatId).FirstOrDefault();

    public override LocString Description
    {
        get
        {
            var key = !IsMutable ? "description" : Owner?.Monster is HollowPlant ? "disguise" : Phase switch
            {
                BeastPhase.Escape => "escape",
                BeastPhase.Extreme => "extreme",
                BeastPhase.Calm => "calm",
                _ => "description"
            };
            var text = ModLocalization.CreateLocString("POWERS.BEAST_RAGE." + key);
            text.Add("Turns", IsMutable ? State.Cycle.Remaining : 6);
            return text;
        }
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredAttack() ? Phase switch
        {
            BeastPhase.Rage => 0.7m,
            BeastPhase.Extreme => 0.6m,
            _ => 1m
        } : 1m;

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing) =>
        target == Owner && Owner.Monster is FrenziedBeast
            ? State.Cycle.LimitLoss(Owner.CurrentHp, Owner.MaxHp, amount) : amount;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Owner && delta < 0 && Owner.Monster is FrenziedBeast beast &&
            State.Cycle.CheckHp(Owner.CurrentHp, Owner.MaxHp))
        {
            ShowPhase();
            if (!beast.IsPerformingMove && beast.MoveStateMachine?.States[FrenziedBeast.Escape] is MoveState flee)
                beast.SetMoveImmediate(flee, forceTransition: true);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer == null || dealer == Owner || !Owner.IsAlive) return;
        if (dealer.IsPlayer && result.UnblockedDamage > 0)
            State.Damage[dealer] = State.Damage.GetValueOrDefault(dealer) + result.UnblockedDamage;
        if (Phase == BeastPhase.Rage && props.IsPoweredAttack()) State.Attacker = dealer;
        if (Owner.Monster?.NextMove.Id is FrenziedBeast.Bite or FrenziedBeast.Rock &&
            Owner.GetCreatureNode() is { } node) await node.RefreshIntents();
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Owner || Owner.Monster is not { IsPerformingMove: true } actor) return;
        foreach (var group in command.Results.SelectMany(hit => hit).GroupBy(r => r.Receiver))
        {
            var target = group.Key;
            if (!target.IsAlive) continue;
            foreach (var mark in target.GetPowerInstances<PreyMarkPower>().Where(p => p.Applier == Owner).ToArray())
                await PowerCmd.Remove(mark);
            if (actor.NextMove.Id == FrenziedBeast.Bite && group.Any(r => r.UnblockedDamage > 0))
                await PowerCmd.Apply<PreyMarkPower>(choiceContext, target, 1, Owner, null);
            if (actor.NextMove.Id == FrenziedBeast.Rock && target.IsPlayer)
                await PowerCmd.Apply<RockStunPower>(choiceContext, target, 1, Owner, null);
        }
    }

    internal Task Advance(BeastPhase started)
    {
        if (Owner.Monster is FrenziedBeast && Owner.IsAlive)
        {
            var previous = Phase;
            State.Cycle.FinishAction(started);
            if (previous != Phase) ShowPhase();
            else DrawTimer();
        }
        return Task.CompletedTask;
    }

    private void ShowPhase()
    {
        if (Owner.GetCreatureNode()?.Visuals.Body is EnemyBody body)
        {
            if (Phase == BeastPhase.Escape) body.SetForm("Run_", "Move_2_Begin");
            if (Phase == BeastPhase.Extreme) body.SetForm("");
        }
        DrawTimer();
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        DrawTimer();
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        DrawTimer();
        return Task.CompletedTask;
    }

    private void DrawTimer()
    {
        if (Owner.Monster is not FrenziedBeast || Owner.GetCreatureNode() is not { } node) return;
        var bar = State.Bar;
        if (Phase == BeastPhase.Calm)
        {
            if (GodotObject.IsInstanceValid(bar)) bar!.QueueFree();
            State.Bar = null;
            return;
        }
        if (!GodotObject.IsInstanceValid(bar))
        {
            var hp = node.GetNodeOrNull<NCreatureStateDisplay>("%HealthBar")?.GetNodeOrNull<NHealthBar>("%HealthBar");
            if (hp?.HpBarContainer == null) return;
            State.Bar = bar = new ColorRect
            {
                Name = "BeastTimer", MouseFilter = Control.MouseFilterEnum.Ignore, Color = new Color("261e24"),
                AnchorTop = 1, AnchorBottom = 1, AnchorRight = 1, OffsetTop = 1, OffsetBottom = 8
            };
            hp.HpBarContainer.AddChild(bar);
        }
        foreach (var child in bar!.GetChildren())
        {
            bar.RemoveChild(child);
            child.QueueFree();
        }
        var cycle = State.Cycle;
        var color = new Color(Phase == BeastPhase.Escape ? "63c4e7" : Phase == BeastPhase.Extreme ? "ff4646" : "ffa537");
        for (var i = 0; i < cycle.Remaining; i++)
            bar.AddChild(new ColorRect
            {
                Color = color, MouseFilter = Control.MouseFilterEnum.Ignore,
                AnchorLeft = (float)i / cycle.Duration, AnchorRight = (float)(i + 1) / cycle.Duration,
                AnchorBottom = 1, OffsetLeft = 1, OffsetRight = -1, OffsetTop = 1, OffsetBottom = -1
            });
    }
}
