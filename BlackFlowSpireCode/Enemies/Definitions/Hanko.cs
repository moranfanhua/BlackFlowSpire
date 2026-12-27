using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Stages.Runtime;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class Hanko : BlackFlowSpireEnemyModel
{
    private const int HeavyAttackRound = 3;
    private const int DoubleShotDamage = 12;
    private const int HeavyShotDamage = 28;
    private const string DoubleShotId = "DOUBLE_SHOT_MOVE";
    private const string HeavyShotId = "HEAVY_SHOT_MOVE";
    private int _lastSmokeRound = -1;

    public override string SourceEnemyId => "enemy_2138_shdbjg";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HANKO.name");
    public override int MinInitialHp => 160;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var doubleShot = SingleTargetAttack(DoubleShotId, () => DoubleShotDamage, hits: 2, presentation: attack =>
        {
            // Both variants emit OnAttack on frames 10 and 16 of the same clip.
            int hit = 0;
            attack.WithAttackerAnim("Attack", 10f / 30f).WithHitFx("vfx/vfx_attack_blunt").OnlyPlayAnimOnce()
                .BeforeDamage(() => ++hit == 2 ? Cmd.CustomScaledWait(0.1f, 6f / 30f) : Task.CompletedTask);
        });
        var heavyShot = SingleTargetAttack(HeavyShotId, () => HeavyShotDamage, presentation: attack =>
            attack.WithAttackerAnim("Combat", 16f / 30f).WithHitFx("vfx/vfx_attack_blunt"));
        return ChangeAttackAtRound(doubleShot, heavyShot, HeavyAttackRound);
    }

    public override Task AfterAddedToRoom() => PowerCmd.Apply<IntangiblePower>(new ThrowingPlayerChoiceContext(),
        LivingInCombatIdOrder(CombatState.Enemies), 1m, Creature, null);

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Creature && creature.IsAlive && delta < 0 && creature.CurrentHp * 2 <= creature.MaxHp)
            SignalBattleWave("HANKO_HALF_HP");
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        UpdateRoundAttack(combatState, HeavyAttackRound, DoubleShotId, HeavyShotId);

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        var round = combatState.RoundNumber;
        // Intangible expires at the end of the enemy turn. Apply round-start smoke before players act.
        if (side != CombatSide.Player || !Creature.IsAlive || round == _lastSmokeRound) return;
        _lastSmokeRound = round;

        var seed = EncounterFactory.TryGetFixedSetup(combatState.Encounter, out var setup)
            ? setup.Seed : combatState.RunState.Rng.Seed;
        var random = new StableRandom(FormattableString.Invariant($"{seed}"), combatState.RunState.CurrentActIndex,
            FormattableString.Invariant($"hanko-smoke/{Creature.CombatId}/{round}"));
        var singleSmoke = random.Next(5) == 0;
        var globalSmoke = round >= HeavyAttackRound && random.Next(10) == 0;

        if (singleSmoke)
        {
            var enemies = LivingInCombatIdOrder(combatState.Enemies).Where(enemy => enemy.CanReceivePowers).ToArray();
            if (enemies.Length > 0)
                await PowerCmd.Apply<IntangiblePower>(choiceContext, enemies[random.Next(enemies.Length)], 1m, Creature, null);
        }
        if (globalSmoke)
            await PowerCmd.Apply<IntangiblePower>(choiceContext, LivingInCombatIdOrder(combatState.Creatures), 1m, Creature, null);
    }

    private static Creature[] LivingInCombatIdOrder(IEnumerable<Creature> creatures) =>
        creatures.Where(creature => creature.IsAlive).OrderBy(creature => creature.CombatId).ToArray();
}
