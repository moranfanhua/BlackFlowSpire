using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FamilySoldier : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1277_sgman";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FAMILY_SOLDIER.name");
    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override string? DeathEffect => FamilyVisuals.Directory + "SoldierDeath.tscn";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash = SingleTargetAttack("SLASH_MOVE", () => 8,
            presentation: attack => EnemyVisuals.Attack(attack, FamilyVisuals.Directory, 17, "Slash"));
        slash.FollowUpState = slash;
        return new MonsterMoveStateMachine([slash], slash);
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented)
            BloodDebtGauge.For(CombatState)?.Add(1);
        return Task.CompletedTask;
    }
}
