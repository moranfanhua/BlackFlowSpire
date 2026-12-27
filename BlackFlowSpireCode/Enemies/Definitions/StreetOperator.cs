using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleEnvironments.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class StreetOperator : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1345_tplamb";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STREET_OPERATOR.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override string? DeathEffect => WoolVisuals.Directory + "Death.tscn";

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (Creature == creature && !wasRemovalPrevented) MagentaSteam.Release(CombatState);
        return Task.CompletedTask;
    }

    protected Creature? Pilot => CombatState.Enemies
        .Where(enemy => enemy.IsHittable && enemy.Monster is BlackFlowSpireEnemyModel
            { SourceEnemyId: "enemy_1347_fyshp" or "enemy_1347_fyshp_2" or "enemy_1347_fyshp_2_b" })
        .OrderBy(enemy => enemy.CombatId).FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slap = SingleTargetAttack("SLAP_MOVE", () => 9, presentation: attack =>
        {
            EnemyVisuals.Attack(attack, WoolVisuals.Directory, 16, "Slap");
            attack.BeforeDamage(() => Pilot is { } pilot
                ? CreatureCmd.GainBlock(pilot, 6, ValueProp.Unpowered, null)
                : Task.CompletedTask);
        });
        slap.FollowUpState = slap;
        return new MonsterMoveStateMachine([slap], slap);
    }
}
