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
public sealed class MicrocoreDepositor : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1434_dsshel";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MICROCORE_DEPOSITOR.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    // Shells are shared within one combat and never occupy a creature slot.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ICombatState, Queue<int>> Shells = new();
    private bool _deposited;

    internal static bool HasShell(ICombatState combat, bool consume = false)
    {
        if (!Shells.TryGetValue(combat, out var queue)) return false;
        while (queue.TryPeek(out var until) && until <= combat.RoundNumber) queue.Dequeue();
        return consume ? queue.TryDequeue(out _) : queue.Count > 0;
    }

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !_deposited && !wasRemovalPrevented)
        {
            _deposited = true;
            Shells.GetOrCreateValue(CombatState).Enqueue(CombatState.RoundNumber + 2);
        }
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = new TargetedAttack(this, "BITE_MOVE", () => 6, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 0.5f), additionalIntents: [new TauntIntent()])
        {
            BeforeSequence = () => PowerCmd.Apply<TauntedPower>(new ThrowingPlayerChoiceContext(),
                CombatState.PlayerCreatures.Where(c => c.IsAlive).ToArray(), 1, Creature, null)
        };
        bite.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite], bite);
    }

    private sealed class TauntIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.MICROCORE_DEPOSITOR.taunt");
    }
}
