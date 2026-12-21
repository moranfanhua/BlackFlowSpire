using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;
using System.Runtime.CompilerServices;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class GreatCloak : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10224_agmess_2";
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GREAT_CLOAK.name");
    public override int MinInitialHp => 28;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override bool RetreatWhenAlone => true;

    // Only a deployed cloak starts the cycle. A pending return never holds victory.
    private static readonly ConditionalWeakTable<ICombatState, StrongBox<int>> Returns = new();

    private void ScheduleReturn() => Returns.GetOrCreateValue(CombatState).Value = CombatState.RoundNumber + 2;

    internal static bool ReturnDue(ICombatState combat) =>
        Returns.TryGetValue(combat, out var next) && combat.CurrentSide == CombatSide.Player &&
        combat.RoundNumber >= next.Value && !combat.Enemies.Any(c => c.IsAlive && c.Monster is GreatCloak) &&
        combat.Enemies.Any(c => c.IsAlive && c.IsPrimaryEnemy &&
            c.Monster is not BlackFlowSpireEnemyModel { RetreatWhenAlone: true } && !HollowPlant.IsCivilian(c));

    internal static async Task Reinforce(ICombatState combat)
    {
        Returns.Remove(combat);
        await CreatureCmd.Add(ModelDb.Monster<GreatCloak>().ToMutable(), combat);
        BlackFlowSpireBattleWaveLayoutPatch.ArrangeAfterSummon(combat);
    }

    public override Task AfterAddedToRoom()
    {
        Returns.Remove(CombatState);
        return PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var volley = AllTargetAttack("VOLLEY_MOVE", 6, a => a.WithAttackerAnim("Attack", 12f / 30f));
        var escape = new MoveState("ESCAPE_MOVE", async _ =>
        {
            ScheduleReturn();
            await CreatureCmd.Escape(Creature);
        }, new EscapeIntent());
        volley.FollowUpState = escape;
        escape.FollowUpState = escape;
        return new MonsterMoveStateMachine([volley, escape], volley);
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented) ScheduleReturn();
        return Task.CompletedTask;
    }
}
