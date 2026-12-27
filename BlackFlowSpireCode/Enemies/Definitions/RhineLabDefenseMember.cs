using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class RhineLabDefenseMember : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1249_lysdb";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.RHINE_LAB_DEFENSE_MEMBER.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 21f / 30f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<BufferPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = SingleTargetAttack("STRIKE_MOVE", () => 9,
            presentation: attack => attack.WithAttackerAnim("Attack", 10f / 30f));
        var doubleStrike = SingleTargetAttack("DOUBLE_STRIKE_MOVE", () => 5, hits: 2,
            presentation: attack => attack.WithAttackerAnim("Attack", 10f / 30f));
        strike.FollowUpState = doubleStrike;
        doubleStrike.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike, doubleStrike], strike);
    }
}
