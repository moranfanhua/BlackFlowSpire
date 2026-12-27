using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleEnvironments.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HotSpringTroublemaker : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1344_ddlamb";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HOT_SPRING_TROUBLEMAKER.name");
    public override int MinInitialHp => 24;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override string? DeathEffect => WoolVisuals.Directory + "Death.tscn";

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (Creature == creature && !wasRemovalPrevented) MagentaSteam.Release(CombatState);
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bump = SingleTargetAttack("BUMP_MOVE", () => 7,
            presentation: attack => EnemyVisuals.Attack(attack, WoolVisuals.Directory, 10, "Bump"));
        bump.FollowUpState = bump;
        return new MonsterMoveStateMachine([bump], bump);
    }
}
