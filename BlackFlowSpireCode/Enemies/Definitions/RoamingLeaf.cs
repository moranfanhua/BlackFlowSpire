using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class RoamingLeaf : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10064_ftyzss";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ROAMING_LEAF.name");
    public override int MinInitialHp => 22;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<ScatterSeedsPower>(new ThrowingPlayerChoiceContext(), Creature, BranchRules.HitsToSplit, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var lash = SingleTargetAttack("LASH_MOVE", () => 7,
            presentation: attack => attack.WithAttackerAnim("Attack", 17f / 30f));
        lash.FollowUpState = lash;
        return new MonsterMoveStateMachine([lash], lash);
    }

    internal async Task Split()
    {
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.Play("Skill");
        await Cmd.CustomScaledWait(0.7f, 0.7f);
        var seed = ModelDb.Monster<CabbageSeed>();
        // Keep a living primary enemy in combat throughout the replacement.
        await DeployOnDeath(seed, seed, seed);
        await CreatureCmd.Escape(Creature);
    }
}
