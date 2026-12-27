using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class FamilyCaster : BlackFlowSpireDisguiseTarget, IBattleGaugeIntent
{
    public override string SourceEnemyId => "enemy_1280_sgmag";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FAMILY_CASTER.name");
    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Incite = "INCITE_MOVE";
    private const string ExtraBolt = "RECKONING_BOLT_MOVE";
    protected virtual int Debt => 1;
    protected virtual int Damage => 6;
    protected virtual int ReckoningDamage => Damage;
    protected virtual bool OpensWithAttack => false;

    string IBattleGaugeIntent.GaugeId => BloodDebtGauge.GaugeId;
    string? IBattleGaugeIntent.ReplacementMove(string move, bool active) => (move, active) switch
    {
        (Incite, true) => ExtraBolt,
        (ExtraBolt, false) => Incite,
        _ => null
    };

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        BloodDebtGauge? Gauge() => BloodDebtGauge.For(actor.Creature.CombatState!);
        MoveState Bolt(string id) => actor.MultiTargetAttack(id,
            () => Gauge()?.Active == true ? ReckoningDamage : Damage, 2,
            attack => attack.WithAttackerAnim("Attack", 14f / 30f));

        var bolt = Bolt("FAMILY_BOLT_MOVE");
        var extra = Bolt(ExtraBolt);
        var incite = new MoveState(Incite, async _ =>
        {
            var body = actor.Creature.GetCreatureNode()?.Visuals.Body as EnemyBody;
            body?.SetForm("Skill_", "Skill_Begin");
            await Cmd.CustomScaledWait(0.75f, 0.75f);
            Gauge()?.Add(Debt);
            if (body != null && Godot.GodotObject.IsInstanceValid(body)) body.SetForm("", "Skill_End");
        }, new InciteIntent(Debt));
        var phase = new ConditionalBranchState("CHECK_DEBT");
        phase.AddState(incite, () => Gauge() is { Active: false });
        phase.AddState(extra, () => true);
        // Replace only the incitement slot. The ordinary shot keeps its place in the cycle.
        bolt.FollowUpState = phase;
        incite.FollowUpState = extra.FollowUpState = bolt;
        return new MonsterMoveStateMachine([phase, incite, bolt, extra], OpensWithAttack ? bolt : phase);
    }

    private sealed class InciteIntent(int debt) : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var text = ModLocalization.CreateLocString("ENEMIES.FAMILY_CASTER.incite");
            text.Add("Debt", debt);
            return text;
        }
    }
}
