using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class ArclightVanguard : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1328_cbjedi";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ARCLIGHT_VANGUARD.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<OffBalancePower>(new ThrowingPlayerChoiceContext(), Creature, OffBalancePower.Threshold, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash = SingleTargetAttack("SLASH_MOVE", () => 11,
            presentation: attack => attack.WithAttackerAnim("Attack", 29f / 30f));
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null),
            new DefendIntent());
        slash.FollowUpState = guard;
        guard.FollowUpState = slash;
        return new MonsterMoveStateMachine([slash, guard], slash);
    }
}
