using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class VolatileSlug : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1021_bslime";
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.VOLATILE_SLUG.name");
    public override int MinInitialHp => 15;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<SlugExplosionPower>(new ThrowingPlayerChoiceContext(), Creature, 8, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var attack = SingleTargetAttack("BITE_MOVE", () => 4,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 14f / 30f));
        attack.FollowUpState = attack;
        return new MonsterMoveStateMachine([attack], attack);
    }
}
