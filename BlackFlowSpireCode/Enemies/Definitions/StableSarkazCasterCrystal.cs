using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class StableSarkazCasterCrystal : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_10079_mpmage";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STABLE_SARKAZ_CASTER_CRYSTAL.name");
    public override int MinInitialHp => 24;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private sealed class EnergyLockIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.STABLE_SARKAZ_CASTER_CRYSTAL.lock");
    }

    protected internal override Task EnterDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Apply<CrystalCountdownPower>(new ThrowingPlayerChoiceContext(), actor.Creature, 3, actor.Creature, null);

    protected internal override Task LeaveDisguise(BlackFlowSpireEnemyModel actor) =>
        actor.Creature.GetPower<CrystalCountdownPower>() is { } timer ? PowerCmd.Remove(timer) : Task.CompletedTask;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        async Task Charge(IReadOnlyList<Creature> targets)
        {
            var crystal = actor.Creature;
            if (crystal.GetPower<CrystalCountdownPower>() is not { } timer) return;
            if (timer.Amount == 3)
                (crystal.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Skill_", "Skill_Begin");
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), timer, -1, crystal, null);
        }

        var first = new MoveState("CHARGE_START_MOVE", Charge, new BuffIntent());
        var second = new MoveState("CHARGE_CONTINUE_MOVE", Charge, new BuffIntent());
        var seal = new MoveState("ENERGY_LOCK_MOVE", async _ =>
        {
            var crystal = actor.Creature;
            var context = new ThrowingPlayerChoiceContext();
            (crystal.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("", "Skill_End");
            foreach (var player in crystal.CombatState!.PlayerCreatures.Where(c => c.IsAlive))
                await PowerCmd.Apply<EnergyLockPower>(context, player, 1, crystal, null);
            if (crystal.GetPower<CrystalCountdownPower>() is { } timer)
                await PowerCmd.ModifyAmount(context, timer, 2, crystal, null);
        }, new EnergyLockIntent());
        first.FollowUpState = second;
        second.FollowUpState = seal;
        seal.FollowUpState = first;
        return new MonsterMoveStateMachine([first, second, seal], first);
    }
}
