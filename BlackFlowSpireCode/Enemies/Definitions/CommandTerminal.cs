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
public sealed class CommandTerminal : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "trap_008_farm";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.COMMAND_TERMINAL.name");
    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    internal override bool RetreatWhenAlone => true;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wait = new MoveState("IDLE_MOVE", _ => Task.CompletedTask, new HiddenIntent());
        wait.FollowUpState = wait;
        return new MonsterMoveStateMachine([wait], wait);
    }

    public override bool ShouldAllowHitting(Creature creature) => creature != Creature;
    public override bool ShouldAllowTargeting(Creature target) => target != Creature;

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented)
            for (int i = 0; i < 3; i++) CombatHealthRuntime.RecordBreach(CombatState);
        return Task.CompletedTask;
    }
}
