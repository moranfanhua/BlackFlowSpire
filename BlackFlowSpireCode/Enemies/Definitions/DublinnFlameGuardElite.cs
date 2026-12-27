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
public sealed class DublinnFlameGuardElite : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1292_duskld_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.DUBLINN_FLAME_GUARD_ELITE.name");
    public override int MinInitialHp => 45;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _revived;

    public override bool ShouldDie(Creature creature) => creature != Creature || _revived;

    public override async Task AfterPreventingDeath(Creature creature)
    {
        _revived = true;
        await CreatureCmd.Heal(creature, 18, playAnim: false);
        (creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Reborn_", "Revive");
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var guard = new MoveState("GUARD_MOVE", _ =>
            CreatureCmd.GainBlock(Creature, 10, ValueProp.Unpowered, null), new DefendIntent());
        var cut = SingleTargetAttack("FLAME_CUT_MOVE", () => 11,
            presentation: a => a.WithAttackerAnim("Attack", 14f / 30f), additionalIntents: [new DebuffIntent()]);
        guard.FollowUpState = cut;
        cut.FollowUpState = guard;
        return new MonsterMoveStateMachine([guard, cut], guard);
    }

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        foreach (var victim in command.Results.SelectMany(hit => hit).Where(r => r.UnblockedDamage > 0)
                     .Select(r => r.Receiver).Where(c => c.IsAlive && c.Player != null).Distinct())
            await BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>(context, victim, 350, Creature);
    }
}
