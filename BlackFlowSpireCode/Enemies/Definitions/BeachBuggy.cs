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
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BEACH_BUGGY.name");
    public override int MinInitialHp => 72;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    protected virtual int BaseDamage => 14;

    protected virtual int PassengerBonus => 3;
    protected virtual int Capacity => 3;
    protected virtual int BoardingLimit => 1;
    protected virtual int AttackFrame => 38;
    protected virtual BuffIntent BoardingIntent => new();

    private IEnumerable<Creature> Passengers => CombatState.Enemies
        .Where(c => c.IsAlive && c.GetPower<BuggyPassengerPower>()?.Applier == Creature);

    // Only transport units whose move sets support suspension. Never board another vehicle or a boss.
    protected virtual bool CanBoard(Creature ally) =>
        ally.Monster is WindHunter or HollowPlant { ActiveDisguise: WindHunter } or SoloStreetPilot ||
        this is not RacingBuggy && BuggyPassengerPower.IsIcefieldPassenger(ally) ||
        ally.Monster is FitnessOperator && StreetPilot.PartnerOf(ally) == null;

    private Creature? NextPassenger() => CombatState.Enemies
        .Where(c => c.IsHittable && !c.HasPower<FlightPower>() && CanBoard(c))
        .OrderBy(c => c.CombatId).FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var load = new MoveState("BOARD_MOVE", async _ =>
        {
            var seats = Math.Min(BoardingLimit, Capacity - Passengers.Count());
            for (var i = 0; i < seats && NextPassenger() is { } passenger; i++)
                await PowerCmd.Apply<BuggyPassengerPower>(new ThrowingPlayerChoiceContext(), passenger, 1, Creature, null);
        }, BoardingIntent);
        var ram = SingleTargetAttack("RAM_MOVE", () => BaseDamage + PassengerBonus * Passengers.Count(),
            presentation: attack => attack.WithAttackerAnim("Attack", AttackFrame / 30f));
        var choose = new ConditionalBranchState("CHECK_PASSENGERS");
        choose.AddState(load, () => Passengers.Count() < Capacity && NextPassenger() != null);
        choose.AddState(ram, () => true);
        load.FollowUpState = ram;
        ram.FollowUpState = choose;
        return new MonsterMoveStateMachine([load, ram, choose], choose);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented) return;
        if (creature != Creature)
        {
            if (BuggyPassengerPower.IsIcefieldPassenger(creature) && Creature.IsAlive &&
                NextMove.Id == "BOARD_MOVE" && NextPassenger() == null &&
                MoveStateMachine?.States["RAM_MOVE"] is MoveState ram)
                SetMoveImmediate(ram, forceTransition: true);
            return;
        }
        foreach (var passenger in Passengers.OrderBy(c => c.CombatId).ToArray())
            await PowerCmd.Remove<BuggyPassengerPower>(passenger);
    }
}
