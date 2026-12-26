using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class YueChangchen : BeachBuggy
{
    public override string SourceEnemyId => "enemy_1302_ymtro_2";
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

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
        if (!wasRemovalPrevented && Creature.IsAlive && NextMove?.Id == "BOARD_MOVE" &&
            NextPassenger() == null && MoveStateMachine?.States["RAM_MOVE"] is MoveState ram)
            SetMoveImmediate(ram, forceTransition: true);
    }

    private sealed class LoadIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.YUE_CHANGCHEN.board");
    }
}
