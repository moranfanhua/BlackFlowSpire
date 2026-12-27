using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class InfusedGrowth : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1137_plasm";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.INFUSED_GROWTH.name");
    public override int MinInitialHp => 9;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override bool StartsWithArrivalWait => true;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var crawl = new MoveState("CRAWL_MOVE", _ => Breakthrough.Advance(this), new SleepIntent());
        var bite = SingleTargetAttack("BITE_MOVE", () => 4,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 12f / 30f));
        var escape = Breakthrough.Exit(this);
        crawl.FollowUpState = bite;
        bite.FollowUpState = escape;
        return new MonsterMoveStateMachine([crawl, bite, escape], crawl);
    }
}
