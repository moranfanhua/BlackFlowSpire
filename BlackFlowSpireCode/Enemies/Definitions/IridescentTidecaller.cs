using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class IridescentTidecaller : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1438_dspred_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.IRIDESCENT_TIDECALLER.name");
    public override int MinInitialHp => 65;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 8, presentation: a => a.WithAttackerAnim("Attack", 22f / 30f));
        var devour = new MoveState("DEVOUR_MOVE", async targets =>
        {
            if (!MicrocoreDepositor.HasShell(CombatState, consume: true)) return;
            await CreatureCmd.TriggerAnim(Creature, "Skill", 1f);
            await CreatureCmd.GainMaxHp(Creature, 15);
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, 4, Creature, null);
            foreach (var ally in CombatState.Enemies.Select(c => c.Monster).OfType<IridescentTidecaller>())
                ally.Refresh();
        }, new DevourIntent());
        var tide = AllTargetAttack("TIDE_MOVE", 10, a => a.WithAttackerAnim("Attack", 22f / 30f));
        var choose = new ConditionalBranchState("CHECK_SHELL");
        choose.AddState(devour, () => MicrocoreDepositor.HasShell(CombatState));
        choose.AddState(bite, () => true);
        bite.FollowUpState = devour.FollowUpState = tide;
        tide.FollowUpState = choose;
        return new MonsterMoveStateMachine([choose, bite, devour, tide], choose);
    }

    private void Refresh()
    {
        if (!Creature.IsAlive || IsPerformingMove || NextMove?.Id is not ("BITE_MOVE" or "DEVOUR_MOVE")) return;
        string id = MicrocoreDepositor.HasShell(CombatState) ? "DEVOUR_MOVE" : "BITE_MOVE";
        if (NextMove.Id != id && MoveStateMachine?.States[id] is MoveState move)
            SetMoveImmediate(move, forceTransition: true);
    }

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        Refresh();
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        Refresh();
        return Task.CompletedTask;
    }

    private sealed class DevourIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.IRIDESCENT_TIDECALLER.devour");
    }
}
