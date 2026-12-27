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
public sealed class BlightedFang : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1390_dhsbr";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLIGHTED_FANG.name");
    public override int MinInitialHp => 31;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _spent;
    private int _until;
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ICombatState, Blight> Fields = new();
    private sealed class Blight { public int Until; }

    internal static void Pollute(ICombatState combat, int layers)
    {
        var field = Fields.GetOrCreateValue(combat);
        field.Until = Math.Max(combat.RoundNumber, field.Until) + layers;
        foreach (var enemy in combat.Enemies)
            if (enemy.Monster is BlightedFang fang && enemy.IsAlive) fang.Hide();
    }

    public override Task AfterAddedToRoom()
    {
        if (Fields.TryGetValue(CombatState, out var field) && field.Until > CombatState.RoundNumber) Hide();
        return Task.CompletedTask;
    }

    private void Hide()
    {
        if (_spent) return;
        _spent = true;
        _until = CombatState.RoundNumber + 1;
    }

    public override bool ShouldAllowTargeting(Creature target) => target != Creature || _until <= CombatState.RoundNumber ||
        !CombatState.Enemies.Any(c => c.IsAlive && c.Monster is not BlightedFang and not BlackFlowSpireEnemyModel { RetreatWhenAlone: true });

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented) BlightedFang.Pollute(CombatState, 1);
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 8, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        bite.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite], bite);
    }
}
