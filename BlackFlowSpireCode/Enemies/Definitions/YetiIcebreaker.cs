using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class YetiIcebreaker : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1069_icebrk_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.YETI_ICEBREAKER.name");
    public override int MinInitialHp => 68;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const string Shatter = "SHATTER_MOVE";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var swing = SingleTargetAttack("AXE_MOVE", () => 12,
            presentation: attack => attack.WithAttackerAnim("Attack", 29f / 30f));
        var windup = new MoveState("WINDUP_MOVE", _ => Task.CompletedTask, new WindupIntent());
        var shatter = SingleTargetAttack(Shatter, () => 20,
            presentation: attack => attack.WithAttackerAnim("Attack", 29f / 30f));
        swing.FollowUpState = windup;
        windup.FollowUpState = shatter;
        shatter.FollowUpState = swing;
        return new MonsterMoveStateMachine([swing, windup, shatter], swing);
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Creature && props.IsPoweredAttack() && target != null && FrozenPower.IsExposed(target) ? 10 : 0;

    public override decimal ModifyDamageCap(Creature? target, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Creature && props.IsPoweredAttack() && NextMove?.Id == Shatter ? 30 : decimal.MaxValue;

    private sealed class WindupIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.YETI_ICEBREAKER.windup");
    }
}
