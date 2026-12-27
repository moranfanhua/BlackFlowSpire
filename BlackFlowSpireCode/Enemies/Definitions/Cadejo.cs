using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Stages.Definitions;
using BlackFlowSpire.Stages.Runtime;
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
public sealed class Cadejo : CadejoBeast
{
    public override string SourceEnemyId => "enemy_2145_cadejo";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.CADEJO.name");
    public override int MinInitialHp => 235;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        // Count completed actions instead of combat rounds. A stun must not advance the deadline.
        var moves = new List<MoveState>();
        for (int cycle = 1; cycle <= 3; cycle++)
        {
            moves.Add(Bite($"BITE_{cycle}_MOVE", 18));
            moves.Add(Howl($"HOWL_{cycle}_MOVE", 24));
            moves.Add(new MoveState($"ROAR_{cycle}_MOVE", async targets =>
            {
                await DamageCmd.Attack(12).FromMonster(this).WithAttackerAnim("Attack", 0.8f).Execute(null);
                if (Creature.IsAlive)
                    await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(),
                        targets.Where(c => c.IsAlive).ToArray(), 1, Creature, null);
            }, new SingleAttackIntent(12), new DebuffIntent()));
        }
        var annihilate = new MoveState("ANNIHILATE_MOVE", async _ =>
        {
            if (!Creature.IsAlive) return;
            bool bossEscape = EncounterFactory.TryGet(CombatState.Encounter, out var setup)
                && setup.Stage?.StageId is "NO_PEACE" or PainSubsidesStage.StageId;
            CombatHealthRuntime.RecordAnnihilation(CombatState, bossEscape);
            if (bossEscape)
            {
                BattleWaves.CancelPending(CombatState);
                foreach (var enemy in CombatState.Enemies.Where(e => e != Creature && e.IsAlive).ToArray())
                    await CreatureCmd.Escape(enemy);
            }
            await CreatureCmd.Escape(Creature);
        }, new AnnihilateIntent());
        moves.Add(annihilate);
        for (int i = 0; i < moves.Count - 1; i++) moves[i].FollowUpState = moves[i + 1];
        annihilate.FollowUpState = annihilate;
        return new MonsterMoveStateMachine(moves, moves[0]);
    }

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented) SignalBattleWave(NoPeaceStage.DefeatedSignal);
        return Task.CompletedTask;
    }

    private sealed class AnnihilateIntent : EscapeIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.CADEJO.annihilate");
    }
}
