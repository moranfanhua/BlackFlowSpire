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
public sealed class RadiantSlug : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1352_eslime";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.RADIANT_SLUG.name");
    public override int MinInitialHp => 18;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<SlugExplosionPower>(new ThrowingPlayerChoiceContext(), Creature, 6, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var attack = SingleTargetAttack("DISCHARGE_MOVE", () => 5,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 12f / 30f));
        attack.FollowUpState = attack;
        return new MonsterMoveStateMachine([attack], attack);
    }
}
