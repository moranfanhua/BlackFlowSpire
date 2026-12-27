using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class AirAmbulance : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10151_nspace_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.AIR_AMBULANCE.name");
    public override int MinInitialHp => 45;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    private bool _wreck;
    internal override bool RetreatWhenAlone => _wreck;
    private Creature? Patient => CombatState.Enemies
        .Where(c => c != Creature && c.IsHittable && c.CurrentHp < c.MaxHp &&
                    c.Monster is not AirAmbulance { _wreck: true })
        .OrderBy(c => c.CurrentHp).ThenBy(c => c.CombatId).FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var rescue = new MoveState("RESCUE_MOVE", async _ =>
        {
            if (Patient is not { } ally) return;
            await CreatureCmd.TriggerAnim(Creature, "Attack", 15f / 30f);
            await CreatureCmd.Heal(ally, 10);
        }, new HealIntent());
        var ram = SingleTargetAttack("RAM_MOVE", () => 8, presentation: a => a.WithAttackerAnim("Attack", 15f / 30f));
        var wait = new MoveState("WRECK_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var choose = new ConditionalBranchState("CHECK_PATIENT");
        choose.AddState(wait, () => _wreck);
        choose.AddState(rescue, () => Patient != null);
        choose.AddState(ram, () => true);
        rescue.FollowUpState = ram;
        ram.FollowUpState = choose;
        wait.FollowUpState = wait;
        return new MonsterMoveStateMachine([choose, rescue, ram, wait], choose);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (delta > 0) RefreshRescue(creature);
        return Task.CompletedTask;
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (!wasRemovalPrevented) RefreshRescue(creature);
        return Task.CompletedTask;
    }

    // A different healer or a kill can remove the last patient before our turn.
    private void RefreshRescue(Creature creature)
    {
        if (!_wreck && !IsPerformingMove && Creature.IsAlive && creature.Side == Creature.Side &&
            NextMove?.Id == "RESCUE_MOVE" && Patient == null)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["RAM_MOVE"], forceTransition: true);
    }

    public override bool ShouldDie(Creature creature) => creature != Creature || _wreck;

    public override async Task AfterPreventingDeath(Creature creature)
    {
        _wreck = true;
        await CreatureCmd.Heal(creature, 15, playAnim: false);
        SetMoveImmediate((MoveState)MoveStateMachine!.States["WRECK_MOVE"], forceTransition: true);
        if (creature.GetCreatureNode()?.Visuals.Body is EnemyBody body) body.SetForm("Wreck_", "Crash");
        await PowerCmd.Remove<FlightPower>(creature);
        await CreatureCmd.GainBlock(creature, 20, ValueProp.Unpowered, null);
    }
}
