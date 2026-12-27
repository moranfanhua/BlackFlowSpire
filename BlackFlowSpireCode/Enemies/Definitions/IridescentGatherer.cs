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
public sealed class IridescentGatherer : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1436_dsdivi_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.IRIDESCENT_GATHERER.name");
    public override int MinInitialHp => 56;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _split;

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (_split || creature != Creature || delta >= 0 || !creature.IsAlive ||
            creature.CurrentHp < 2 || creature.CurrentHp * 2 > creature.MaxHp) return;
        _split = true;
        int share = creature.CurrentHp / 2;
        var child = (IridescentGatherer)ModelDb.Monster<IridescentGatherer>().ToMutable();
        child._split = true;
        await CreatureCmd.SetCurrentHp(creature, creature.CurrentHp - share);
        var spawned = await CreatureCmd.Add(child, CombatState);
        await CreatureCmd.SetMaxAndCurrentHp(spawned, share);
        if (CombatState.CurrentSide == CombatSide.Player) WaitOnArrival(child);
        BlackFlowSpire.Integration.Patches.Combat.BlackFlowSpireBattleWaveLayoutPatch.ArrangeAfterSummon(CombatState);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slam = SingleTargetAttack("SLAM_MOVE", () => 11, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        slam.FollowUpState = slam;
        return new MonsterMoveStateMachine([slam], slam);
    }
}
