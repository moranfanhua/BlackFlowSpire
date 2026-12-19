using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BlackFlowSpire.Combat;

internal static class Breakthrough
{
    internal static async Task Advance(BlackFlowSpireEnemyModel actor)
    {
        if (actor.Creature.GetCreatureNode()?.Visuals.Body is not EnemyBody body) return;
        body.Play("Move");
        await Cmd.CustomScaledWait(0.6f, 0.6f);
        if (Godot.GodotObject.IsInstanceValid(body)) body.Play("Idle");
    }

    internal static MoveState Warning(BlackFlowSpireEnemyModel actor) =>
        new("BREACH_WARNING_MOVE", _ => Advance(actor), new BreachIntent("warning"));

    internal static MoveState Exit(BlackFlowSpireEnemyModel actor)
    {
        var exit = new MoveState("BREACH_MOVE", async _ =>
        {
            await Advance(actor);
            if (actor.Creature is not { IsAlive: true, CombatState: { } combat }) return;
            CombatHealthRuntime.RecordBreach(combat);
            await CreatureCmd.Escape(actor.Creature);
        }, new BreachIntent("exit"));
        exit.FollowUpState = exit;
        return exit;
    }

    private sealed class BreachIntent(string key) : EscapeIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.BREACH." + key);
    }
}
