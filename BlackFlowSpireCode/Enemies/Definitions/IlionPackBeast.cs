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
public sealed class IlionPackBeast : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10159_mntrjn";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ILION_PACK_BEAST.name");
    public override int MinInitialHp => 56;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    // A transient move must never resolve a follow-up ID in the passenger's machine.
    private sealed class RidingMoveState() : MoveState("RIDING_MOVE", _ => Task.CompletedTask, new SleepIntent())
    {
        public override bool CanTransitionAway => false;
    }

    private readonly Dictionary<Creature, MoveState> _passengers = new();

    public override bool ShouldAllowHitting(Creature creature) => !_passengers.ContainsKey(creature);
    public override bool ShouldAllowTargeting(Creature target) => !_passengers.ContainsKey(target);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var load = new MoveState("LOAD_MOVE", _ =>
        {
            var passenger = CombatState.Enemies.Where(c => c.IsHittable && c.Monster is TranslationBaseAlpha or CarrionStalker)
                .OrderBy(c => c.CombatId).FirstOrDefault();
            if (passenger?.Monster is { } monster && _passengers.Count < 5)
            {
                _passengers.Add(passenger, monster.NextMove);
                monster.SetMoveImmediate(new RidingMoveState(), forceTransition: true);
                if (passenger.GetCreatureNode() is { } node) node.Visuals.Modulate = new Godot.Color(1, 1, 1, 0.35f);
            }
            return Task.CompletedTask;
        }, new BuffIntent());
        var ram = SingleTargetAttack("RAM_MOVE", () => 15 - 2 * _passengers.Keys.Count(p => p.IsAlive),
            presentation: a => a.WithAttackerAnim("Attack", 0.3f));
        load.FollowUpState = ram;
        ram.FollowUpState = load;
        return new MonsterMoveStateMachine([load, ram], load);
    }

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented) return Task.CompletedTask;
        if (creature != Creature)
        {
            if (_passengers.Remove(creature) && Creature.GetCreatureNode() is { } beast)
                return beast.RefreshIntents();
            return Task.CompletedTask;
        }
        foreach (var (passenger, resume) in _passengers)
        {
            if (!passenger.IsAlive) continue;
            passenger.Monster!.SetMoveImmediate(resume, forceTransition: true);
            if (passenger.GetCreatureNode() is { } node) node.Visuals.Modulate = Godot.Colors.White;
        }
        _passengers.Clear();
        return Task.CompletedTask;
    }
}
