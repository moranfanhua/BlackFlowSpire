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

[RegisterPower]
public sealed class BloodPactPower : STS2RitsuLib.Scaffolding.Content.ModPowerTemplate
{
    public override MegaCrit.Sts2.Core.Entities.Powers.PowerType Type => MegaCrit.Sts2.Core.Entities.Powers.PowerType.Buff;
    public override MegaCrit.Sts2.Core.Entities.Powers.PowerStackType StackType => MegaCrit.Sts2.Core.Entities.Powers.PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<StrengthPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<StrengthPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLOODTHIRSTY_CASTER.pact");
    public override LocString Description => ModLocalization.CreateLocString("ENEMIES.BLOODTHIRSTY_CASTER.desc");

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants) =>
        side == Owner.Side && participants.Contains(Owner) && Owner.IsAlive
            ? CreatureCmd.Damage(context, Owner, 4, ValueProp.Unpowered | ValueProp.Unblockable, null, null)
            : Task.CompletedTask;
}

[RegisterMonster]
public sealed class BloodthirstyCaster : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_9002_adsham";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLOODTHIRSTY_CASTER.name");
    public override int MinInitialHp => 52;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private Creature? Candidate => CombatState.Enemies.Where(c => c != Creature && c.IsAlive && !c.HasPower<BloodPactPower>())
        .OrderByDescending(c => c.MaxHp).ThenBy(c => c.CombatId).FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var pact = new MoveState("PACT_MOVE", async _ =>
        {
            if (Candidate is not { } ally) return;
            await CreatureCmd.TriggerAnim(Creature, "Skill", 63f / 30f);
            var context = new ThrowingPlayerChoiceContext();
            await PowerCmd.Apply<BloodPactPower>(context, ally, 1, Creature, null);
            if (ally.HasPower<BloodPactPower>()) await PowerCmd.Apply<StrengthPower>(context, ally, 3, Creature, null);
        }, new BuffIntent());
        var bolt = SingleTargetAttack("BOLT_MOVE", () => 10, presentation: a => a.WithAttackerAnim("Attack", 17f / 30f));
        var check = new ConditionalBranchState("CHECK_PACT");
        check.AddState(pact, () => Candidate != null);
        check.AddState(bolt, () => true);
        pact.FollowUpState = bolt;
        bolt.FollowUpState = check;
        return new MonsterMoveStateMachine([check, pact, bolt], check);
    }

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (Creature.IsAlive && !IsPerformingMove && NextMove?.Id == "PACT_MOVE" && Candidate == null &&
            MoveStateMachine?.States["BOLT_MOVE"] is MoveState bolt)
            SetMoveImmediate(bolt, forceTransition: true);
        return Task.CompletedTask;
    }
}
