using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class ArclightMirrorGuard : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1329_cbshld";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ARCLIGHT_MIRROR_GUARD.name");
    public override int MinInitialHp => 56;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<HardCarapacePower>(new ThrowingPlayerChoiceContext(), Creature, 8, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = SingleTargetAttack("STRIKE_MOVE", () => 11,
            presentation: attack => attack.WithAttackerAnim("Attack", 27f / 30f));
        strike.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike], strike);
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        // Consume after each resolved hit, including hits reduced to zero. Previews never reach this hook.
        if (target != Creature || result.Receiver != Creature || !props.IsPoweredAttack() ||
            Creature.GetPower<HardCarapacePower>() is not { } armor) return Task.CompletedTask;
        return PowerCmd.ModifyAmount(choiceContext, armor, -Math.Min(2, armor.Amount), Creature, null);
    }
}
