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
public sealed class Demolitionist : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1076_bsthmr";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.DEMOLITIONIST.name");
    public override int MinInitialHp => 65;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var blast = AdjacentSplashAttack("BLAST_MOVE", () => 14, () => 6,
            attack => attack.WithAttackerAnim("Attack", 48f / 30f).WithHitFx("vfx/vfx_attack_blunt"));
        var reload = new MoveState("RELOAD_MOVE", _ => CreatureCmd.GainBlock(Creature, 10, ValueProp.Unpowered, null),
            new DefendIntent());
        blast.FollowUpState = reload;
        reload.FollowUpState = blast;
        return new MonsterMoveStateMachine([blast, reload], blast);
    }
}
