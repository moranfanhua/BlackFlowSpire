using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class PathfinderWarrior : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1212_mtrfol";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.PATHFINDER_WARRIOR.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash = SingleTargetAttack("SLASH_MOVE", () => 9,
            presentation: attack => attack.WithAttackerAnim("Attack", 12f / 30f));
        var guard = SingleTargetAttack("GUARDED_STRIKE_MOVE", () => 7,
            presentation: attack => attack.WithAttackerAnim("Attack", 12f / 30f)
                .BeforeDamage(() => CreatureCmd.GainBlock(Creature, 6, ValueProp.Unpowered, null)),
            additionalIntents: [new DefendIntent()]);
        slash.FollowUpState = guard;
        guard.FollowUpState = slash;
        return new MonsterMoveStateMachine([slash, guard], slash);
    }
}
