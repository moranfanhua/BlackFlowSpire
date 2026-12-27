using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class YueChangchen : BeachBuggy
{
    public override string SourceEnemyId => "enemy_1302_ymtro_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.YUE_CHANGCHEN.name");
    public override int MinInitialHp => 104;
    public override float DeathAnimLengthOverride => 1f;

    protected override int BaseDamage => 20;
    protected override int PassengerBonus => 2;
    protected override int Capacity => 4;
    protected override int BoardingLimit => 2;
    protected override int AttackFrame => 17;
    protected override BuffIntent BoardingIntent => new LoadIntent();
    protected override bool CanBoard(Creature ally) => BuggyPassengerPower.IsIcefieldPassenger(ally);

    private sealed class LoadIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.YUE_CHANGCHEN.board");
    }
}
