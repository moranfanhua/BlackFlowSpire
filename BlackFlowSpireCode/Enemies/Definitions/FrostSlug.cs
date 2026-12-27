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
public class FrostSlug : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1067_snslime";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FROST_SLUG.name");
    public override int MinInitialHp => 14;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    protected virtual int Damage => 4;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<SlugExplosionPower>(new ThrowingPlayerChoiceContext(), Creature, Damage, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var attack = SingleTargetAttack("BITE_MOVE", () => Damage,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 14f / 30f));
        attack.FollowUpState = attack;
        return new MonsterMoveStateMachine([attack], attack);
    }
}
