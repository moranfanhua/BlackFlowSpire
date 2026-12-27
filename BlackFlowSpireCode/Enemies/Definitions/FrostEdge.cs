using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FrostEdge : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1065_snwolf_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FROST_EDGE.name");
    public override int MinInitialHp => 46;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var blade = SingleTargetAttack("ICE_BLADE_MOVE", () => 9,
            presentation: attack => attack.WithAttackerAnim("Attack", 16f / 30f));
        var slash = SingleTargetAttack("SLASH_MOVE", () => 12,
            presentation: attack => attack.WithAttackerAnim("Attack", 16f / 30f));
        blade.FollowUpState = slash;
        slash.FollowUpState = blade;
        return new MonsterMoveStateMachine([blade, slash], blade);
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Creature && props.IsPoweredAttack() && target != null && FrozenPower.IsExposed(target) ? 6 : 0;
}
