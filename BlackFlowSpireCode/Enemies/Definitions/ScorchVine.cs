using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class ScorchVine : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10067_ftsjc";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SCORCH_VINE.name");
    public override int MinInitialHp => 40;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Burst = "FIRE_BURST_MOVE";

    protected virtual int BurstDamage => 13;
    protected virtual int LashDamage => 7;
    protected virtual int BurnAmount => NextMove.Id == Burst ? 500 : 250;
    protected virtual string HeatDescriptionKey => "ENEMIES.SCORCH_VINE.heat";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var heat = new MoveState("HEAT_MOVE", _ => IgnitePlants(), new IgniteIntent(HeatDescriptionKey));
        var burst = AllTargetAttack(Burst, BurstDamage, attack => attack.WithAttackerAnim("Attack", 22f / 30f));
        var lash = SingleTargetAttack("LASH_MOVE", () => LashDamage,
            presentation: attack => attack.WithAttackerAnim("Attack", 22f / 30f));
        heat.FollowUpState = burst;
        burst.FollowUpState = lash;
        lash.FollowUpState = lash;
        return new MonsterMoveStateMachine([heat, burst, lash], heat);
    }

    private sealed class IgniteIntent(string key) : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString(key);
    }

    protected virtual async Task IgnitePlants()
    {
        var combat = CombatState;
        var random = new StableRandom(FormattableString.Invariant($"{combat.RunState.Rng.Seed}"),
            combat.RunState.CurrentActIndex, FormattableString.Invariant($"ignite/{Creature.CombatId}"));
        var candidates = combat.Enemies.Where(c => c.IsAlive && c.Monster is CabbageSeed { Ignited: false })
            .OrderBy(c => c.CombatId).ToArray();
        if (candidates.Length > 0 && candidates[random.Next(candidates.Length)].Monster is CabbageSeed seed)
            await seed.Ignite(Creature);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        int injury = BurnAmount;
        foreach (var victim in command.Results.SelectMany(hit => hit)
            .Where(r => r.UnblockedDamage > 0).Select(r => r.Receiver).Distinct())
            await BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>(choiceContext, victim, injury, Creature);
    }
}
