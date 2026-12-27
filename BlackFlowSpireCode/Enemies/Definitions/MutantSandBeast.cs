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

public abstract class SplittingMutant : BlackFlowSpireEnemyModel
{
    protected abstract int Offspring { get; }
    private bool _split;

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented || _split) return Task.CompletedTask;
        _split = true;
        return DeployOnDeath(Enumerable.Repeat<MonsterModel>(ModelDb.Monster<InfusedGrowth>(), Offspring).ToArray());
    }
}

[RegisterMonster]
public sealed class MutantSandBeast : SplittingMutant
{
    public override string SourceEnemyId => "enemy_1131_sbeast";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MUTANT_SAND_BEAST.name");
    public override int MinInitialHp => 33;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 40f / 30f;
    protected override int Offspring => 2;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 9, presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        bite.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite], bite);
    }
}
