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
public sealed class SeniorSanctumCaretaker : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10089_hlsprt_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SENIOR_SANCTUM_CARETAKER.name");
    public override int MinInitialHp => 55;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Support = "SUPPORT_MOVE";
    private const string Fallback = "FALLBACK_MOVE";
    private IEnumerable<Creature> Patients => CombatState.Enemies.Where(c =>
        c != Creature && c.IsAlive && c.CurrentHp < c.MaxHp);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState Strike(string id) => SingleTargetAttack(id, () => 10,
            presentation: a => a.WithAttackerAnim("Attack", 20f / 30f));
        var support = new MoveState(Support, _ => SupportAllies(), new SupportIntent());
        var fallback = Strike(Fallback);
        var strike = Strike("STRIKE_MOVE");
        var choose = new ConditionalBranchState("CHECK_PATIENTS");
        choose.AddState(support, () => Patients.Any());
        choose.AddState(fallback, () => true);
        support.FollowUpState = strike;
        fallback.FollowUpState = strike.FollowUpState = choose;
        return new MonsterMoveStateMachine([choose, support, fallback, strike], choose);
    }

    private async Task SupportAllies()
    {
        var targets = Patients.OrderBy(c => c.CurrentHp).ThenBy(c => c.CombatId).Take(5).ToArray();
        await CreatureCmd.TriggerAnim(Creature, "Skill", 25f / 30f);
        foreach (var ally in targets)
        {
            if (!ally.IsAlive || ally.CombatState != CombatState) continue;
            await CreatureCmd.Heal(ally, 8);
            if (ally.Monster is IEnemyAmmoReceiver receiver) await receiver.SupplyAmmo(Creature);
        }
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) => RefreshSupport(creature);
    public override Task AfterCreatureAddedToCombat(Creature creature) => RefreshSupport(creature);
    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) => RefreshSupport(creature);

    private Task RefreshSupport(Creature ally)
    {
        // Only a replacement attack can change back to support. The strike after a heal is mandatory.
        if (ally == Creature || ally.Side != Creature.Side || !Creature.IsAlive || IsPerformingMove ||
            NextMove?.Id is not (Support or Fallback)) return Task.CompletedTask;
        string id = Patients.Any() ? Support : Fallback;
        if (id != NextMove.Id && MoveStateMachine?.States[id] is MoveState next)
            SetMoveImmediate(next, forceTransition: true);
        return Task.CompletedTask;
    }

    private sealed class SupportIntent : HealIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.SENIOR_SANCTUM_CARETAKER.support");
    }
}
