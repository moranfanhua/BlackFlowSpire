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
public sealed class NourishedRunner : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1147_dshond_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.NOURISHED_RUNNER.name");
    public override int MinInitialHp => 34;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _empowered;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var rush = SingleTargetAttack("RUSH_MOVE", () => 8, presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        var rip = SingleTargetAttack("RIP_MOVE", () => 5, hits: 2,
            presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        rush.FollowUpState = rip;
        rip.FollowUpState = rush;
        return new MonsterMoveStateMachine([rush, rip], rush);
    }

    public override Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (_empowered || !Creature.IsAlive || command.Attacker != Creature ||
            !command.Results.SelectMany(h => h).Any(hit => hit.UnblockedDamage > 0)) return Task.CompletedTask;
        _empowered = true;
        return PowerCmd.Apply<StrengthPower>(context, Creature, 2, Creature, null);
    }
}
