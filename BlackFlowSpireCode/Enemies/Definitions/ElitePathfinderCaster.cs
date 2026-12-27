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
public sealed class ElitePathfinderCaster : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1214_mtrmgc_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ELITE_PATHFINDER_CASTER.name");
    public override int MinInitialHp => 46;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var fireball = SingleTargetAttack("FIREBALL_MOVE", () => 13, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var reload = new MoveState("RELOAD_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null),
            new DefendIntent());
        fireball.FollowUpState = reload;
        reload.FollowUpState = fireball;
        return new MonsterMoveStateMachine([fireball, reload], fireball);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        foreach (var target in command.Results.SelectMany(hit => hit)
                     .Where(r => r.UnblockedDamage > 0).Select(r => r.Receiver).Distinct())
            await BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>(choiceContext, target, 500, Creature);
    }
}
