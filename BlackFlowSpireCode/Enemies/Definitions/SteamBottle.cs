using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleEnvironments.Definitions;
using BlackFlowSpire.Integration.Adapters;
using BlackFlowSpire.Integration.Patches.Combat;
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
public sealed class SteamBottle : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "trap_123_stmbot";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STEAM_BOTTLE.name");
    public override int MinInitialHp => 8;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    internal override bool RetreatWhenAlone => true;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wait = new MoveState("IDLE_MOVE", _ => Task.CompletedTask, new HiddenIntent());
        wait.FollowUpState = wait;
        return new MonsterMoveStateMachine([wait], wait);
    }

    public override async Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented) return;
        var combat = CombatState;
        BattleEnvironmentRuntime.Remove<MagentaSteam>(combat);
        var monsters = combat.Enemies.Where(c => c.IsAlive).Select(c => c.Monster).ToArray();
        foreach (var boss in monsters.OfType<Dolly>()) await boss.BreakFleece(16);
        foreach (var friend in monsters.OfType<GoodFriend>()) await friend.Detonate(true);
    }
}
