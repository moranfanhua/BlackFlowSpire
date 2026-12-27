using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleEnvironments.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class UrbanWindrunner : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1348_rllamb";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.URBAN_WINDRUNNER.name");
    public override int MinInitialHp => 22;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 20f / 30f;
    internal override string? DeathEffect => WoolVisuals.Directory + "Death.tscn";
    private bool _detonating;
    private bool _split;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var dash = SingleTargetAttack("DASH_MOVE", () => 6,
            presentation: attack => EnemyVisuals.Attack(attack, WoolVisuals.Directory, 20, "Dash", "Rush"),
            additionalIntents: [new SingleAttackIntent(8)]);
        dash.FollowUpState = dash;
        return new MonsterMoveStateMachine([dash], dash);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (_detonating || !IsPerformingMove || command.Attacker != Creature || !Creature.IsAlive) return;
        _detonating = true;
        await DamageCmd.Attack(8).FromMonster(this).WithNoAttackerAnim().WithHitVfxNode(target =>
        {
            if (target.GetCreatureNode() is not { } node || target.GetVfxContainer() is not { } layer) return null;
            return EnemyVisuals.CreateEffect(WoolVisuals.Directory + "Burst.tscn",
                layer.GetGlobalTransform().AffineInverse() * node.VfxSpawnPosition);
        }).Execute(choiceContext);
        if (Creature.IsAlive) await CreatureCmd.Kill(Creature, force: true);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented || _split) return;
        _split = true;
        MagentaSteam.Release(CombatState);
        await DeployOnDeath(ModelDb.Monster<HotSpringTroublemaker>(), ModelDb.Monster<StreetOperator>());
    }
}
