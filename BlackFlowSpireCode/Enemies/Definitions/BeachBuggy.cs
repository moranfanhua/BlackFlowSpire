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
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class BeachBuggy : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1263_durbus";
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BEACH_BUGGY.name");
    public override int MinInitialHp => 72;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    protected virtual int BaseDamage => 14;

    private IEnumerable<Creature> Passengers => CombatState.Enemies
        .Where(c => c.IsAlive && c.GetPower<BuggyPassengerPower>()?.Applier == Creature);

    // Only transport units whose move sets support suspension. Never board another vehicle or a boss.
    private Creature? NextPassenger() => CombatState.Enemies
        .Where(c => c.IsHittable && c.GetPower<FlightPower>() == null &&
            (c.Monster is WindHunter or HollowPlant { ActiveDisguise: WindHunter } or SoloStreetPilot ||
             this is not RacingBuggy && BuggyPassengerPower.IsIcefieldPassenger(c) ||
             c.Monster is FitnessOperator && StreetPilot.PartnerOf(c) == null))
        .OrderBy(c => c.CombatId).FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var load = new MoveState("BOARD_MOVE", async _ =>
        {
            if (Passengers.Count() < 3 && NextPassenger() is { } passenger)
                await PowerCmd.Apply<BuggyPassengerPower>(new ThrowingPlayerChoiceContext(), passenger, 1, Creature, null);
        }, new BuffIntent());
        var ram = SingleTargetAttack("RAM_MOVE", () => BaseDamage + 3 * Passengers.Count(),
            presentation: attack => attack.WithAttackerAnim("Attack", 38f / 30f));
        var choose = new ConditionalBranchState("CHECK_PASSENGERS");
        choose.AddState(load, () => Passengers.Count() < 3 && NextPassenger() != null);
        choose.AddState(ram, () => true);
        load.FollowUpState = ram;
        ram.FollowUpState = choose;
        return new MonsterMoveStateMachine([load, ram, choose], choose);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented) return;
        foreach (var passenger in Passengers.OrderBy(c => c.CombatId).ToArray())
            await PowerCmd.Remove<BuggyPassengerPower>(passenger);
    }
}
