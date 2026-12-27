using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleDevices.Definitions;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class DeLeon : DeLeonBase
{
    public override string SourceEnemyId => "enemy_2140_shsgzd";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.DE_LEON.name");
    public override int MinInitialHp => 176;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Guard = "GUARD_MOVE";
    private const string Exit = "FULL_HAUL_MOVE";
    private bool HasGold => GoldBarDevice.Target(CombatState) != null;

    // Opening formations deploy the device at combat start. Reinforcements enter live combat directly.
    public override Task AfterAddedToRoom() => CombatManager.Instance.IsInProgress
        ? new GoldBarDevice().Deploy(CombatState) : Task.CompletedTask;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var guard = new MoveState(Guard, _ => CreatureCmd.GainBlock(Creature, 12, ValueProp.Unpowered, null),
            new DefendIntent());
        var (launch, bomb) = AirMoves(11, 1);
        var exit = new MoveState(Exit, _ => FullHaul(), new FullHaulIntent());
        var ground = new ConditionalBranchState("GROUND_PHASE");
        ground.AddState(exit, () => HasGold && CombatState.RoundNumber >= 4);
        ground.AddState(guard, () => HasGold);
        ground.AddState(launch, () => true);
        guard.FollowUpState = launch;
        bomb.FollowUpState = ground;
        exit.FollowUpState = bomb;
        return new MonsterMoveStateMachine([guard, launch, bomb, exit, ground], guard);
    }

    private async Task FullHaul()
    {
        if (GoldBarDevice.Target(CombatState) is not { } bar)
        {
            await TakeOff();
            return;
        }
        Body?.Play("Exit");
        await Cmd.CustomScaledWait(1f, 65f / 30f);
        await CreatureCmd.Escape(bar);
        await CreatureCmd.Escape(Creature);
    }

    private void ShowMove(string id)
    {
        if (NextMove?.Id != id && MoveStateMachine?.States.GetValueOrDefault(id) is MoveState move)
            SetMoveImmediate(move, forceTransition: true);
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !Creature.IsAlive) return Task.CompletedTask;
        if (!HasGold) return GoldRemoved();
        // Present the fourth-turn escape before the player acts. Only the move itself can take the bar.
        if (combatState.RoundNumber >= 4) ShowMove(Exit);
        return Task.CompletedTask;
    }

    internal async Task GoldRemoved()
    {
        if (!Creature.HasPower<PlunderPower>())
            await PowerCmd.Apply<PlunderPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
        foreach (var control in Creature.Powers.Where(PlunderPower.IsControl).ToArray())
            await PowerCmd.Remove(control);
        if (!IsPerformingMove) ShowMove(Airborne ? Bomb : Launch);
    }

    private sealed class FullHaulIntent : EscapeIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.DE_LEON.exit");
    }
}
