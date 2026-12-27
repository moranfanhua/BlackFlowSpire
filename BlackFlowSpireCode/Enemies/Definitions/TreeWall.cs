using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TreeWall : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10069_ftlsj_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TREE_WALL.name");
    public override int MinInitialHp => 78;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Protect = "PROTECT_MOVE";
    private const string Brace = "BRACE_MOVE";
    private const string Ram = "RAM_MOVE";
    private IEnumerable<Creature> Allies => CombatState.Enemies.Where(c => c != Creature && c.IsAlive);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var protect = new MoveState(Protect, async _ =>
        {
            foreach (var ally in Allies.OrderBy(c => c.CombatId).ToArray())
                await CreatureCmd.GainBlock(ally, 12, ValueProp.Unpowered, null);
        }, new WallIntent("protect"));
        var brace = new MoveState(Brace, _ => CreatureCmd.GainBlock(Creature, 18, ValueProp.Unpowered, null),
            new WallIntent("brace"));
        var ram = SingleTargetAttack(Ram, () => 10,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 17f / 30f));

        var choose = new ConditionalBranchState("CHECK_ALLIES");
        choose.AddState(protect, () => Allies.Any());
        choose.AddState(ram, () => true);
        var afterProtect = new ConditionalBranchState("CHECK_BRACE");
        afterProtect.AddState(brace, () => Allies.Any());
        afterProtect.AddState(ram, () => true);
        protect.FollowUpState = afterProtect;
        brace.FollowUpState = ram.FollowUpState = choose;
        return new MonsterMoveStateMachine([choose, afterProtect, protect, brace, ram], choose);
    }

    public override Task AfterCreatureAddedToCombat(Creature creature) => RefreshPlan();

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) => RefreshPlan();

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants,
        ICombatState combatState) => RefreshPlan();

    private Task RefreshPlan()
    {
        if (!Creature.IsAlive || IsPerformingMove || NextMove?.Id is not (Protect or Brace or Ram))
            return Task.CompletedTask;
        var move = Allies.Any() ? (NextMove.Id == Ram ? Protect : NextMove.Id) : Ram;
        if (move != NextMove.Id && MoveStateMachine?.States[move] is MoveState state)
            SetMoveImmediate(state, forceTransition: true);
        return Task.CompletedTask;
    }

    private sealed class WallIntent(string action) : DefendIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.TREE_WALL." + action);
    }
}
