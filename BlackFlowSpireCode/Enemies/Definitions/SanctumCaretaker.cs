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
public sealed class SanctumCaretaker : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10089_hlsprt";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SANCTUM_CARETAKER.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Support = "SUPPORT_MOVE";
    private const string Attack = "STRIKE_MOVE";
    private IEnumerable<Creature> Allies => CombatState.Enemies.Where(c => c != Creature && c.IsAlive);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var support = new MoveState(Support, _ => SupportAllies(), new SupportIntent());
        var strike = SingleTargetAttack(Attack, () => 7, presentation: a => a.WithAttackerAnim("Attack", 20f / 30f));
        var choose = new ConditionalBranchState("CHECK_ALLIES");
        choose.AddState(support, () => Allies.Any());
        choose.AddState(strike, () => true);
        support.FollowUpState = strike;
        strike.FollowUpState = choose;
        return new MonsterMoveStateMachine([choose, support, strike], choose);
    }

    private async Task SupportAllies()
    {
        // Freeze one ordered group for both effects. A full-health ally can still need ammunition.
        var targets = Allies.OrderBy(c => c.CurrentHp).ThenBy(c => c.CombatId).Take(3).ToArray();
        await CreatureCmd.TriggerAnim(Creature, "Skill", 25f / 30f);
        foreach (var ally in targets)
        {
            if (!ally.IsAlive || ally.CombatState != CombatState) continue;
            if (ally.CurrentHp < ally.MaxHp) await CreatureCmd.Heal(ally, 6);
            if (ally.Monster is IEnemyAmmoReceiver receiver) await receiver.SupplyAmmo(Creature);
        }
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (!wasRemovalPrevented && creature.Side == Creature.Side && Creature.IsAlive &&
            NextMove?.Id == Support && !Allies.Any() && MoveStateMachine?.States[Attack] is MoveState strike)
            SetMoveImmediate(strike, forceTransition: true);
        return Task.CompletedTask;
    }

    private sealed class SupportIntent : HealIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.SANCTUM_CARETAKER.support");
    }
}
