using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class BlackwaterSlug : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1246_aslime";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLACKWATER_SLUG.name");
    public override int MinInitialHp => 14;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var attack = SingleTargetAttack("BITE_MOVE", () => 5,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 32f / 30f));
        attack.FollowUpState = attack;
        var emerge = new MoveState("EMERGE_MOVE", _ => Task.CompletedTask, new SleepIntent());
        emerge.FollowUpState = attack;
        return new MonsterMoveStateMachine([emerge, attack], emerge);
    }
}
