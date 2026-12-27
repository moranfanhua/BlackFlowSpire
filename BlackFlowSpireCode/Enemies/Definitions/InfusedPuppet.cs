using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class InfusedPuppet : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1130_infstr";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.INFUSED_PUPPET.name");
    public override int MinInitialHp => 34;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _split;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var ram = actor.SingleTargetAttack("RAM_MOVE", () => 9,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 10f / 30f));
        ram.FollowUpState = ram;
        return new MonsterMoveStateMachine([ram], ram);
    }

    // Only the real puppet has this hook. Revealing a disguise never splits it.
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented || _split) return;
        _split = true;
        await Cmd.CustomScaledWait(0.2f, 0.2f);
        var spawn = ModelDb.Monster<InfusedGrowth>();
        await DeployOnDeath(spawn, spawn);
    }
}
