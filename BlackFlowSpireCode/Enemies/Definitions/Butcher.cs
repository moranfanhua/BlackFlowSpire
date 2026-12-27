using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class Butcher : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1034_laxe";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BUTCHER.name");
    public override int MinInitialHp => 56;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task BeforeCombatStart() => CreatureCmd.GainBlock(Creature, 6, ValueProp.Unpowered, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null), new DefendIntent());
        MoveState Strike(string id, int damage) => SingleTargetAttack(id, () => damage, presentation: attack =>
            attack.WithAttackerAnim("Attack", 28f / 30f).WithHitFx("vfx/vfx_attack_slash"));
        var cleave = Strike("CLEAVE_MOVE", 15);
        var swing = Strike("SWING_MOVE", 9);
        guard.FollowUpState = cleave;
        cleave.FollowUpState = swing;
        swing.FollowUpState = guard;
        return new MonsterMoveStateMachine([guard, cleave, swing], guard);
    }
}
