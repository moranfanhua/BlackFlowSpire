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
public sealed class ShellseaRunner : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1147_dshond";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SHELLSEA_RUNNER.name");
    public override int MinInitialHp => 24;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _rushed;
    private bool _used;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var rush = SingleTargetAttack("RUSH_MOVE", () => 7, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var rip = SingleTargetAttack("RIP_MOVE", () => 5, hits: 2, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var next = new ConditionalBranchState("AFTER_RUSH");
        next.AddState(rip, () => _rushed && !_used);
        next.AddState(rush, () => true);
        rush.FollowUpState = next;
        rip.FollowUpState = rush;
        return new MonsterMoveStateMachine([rush, rip, next], rush);
    }

    public override Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker != Creature) return Task.CompletedTask;
        if (_rushed) _used = true;
        else if (!FullyBlocked(command)) _rushed = true;
        return Task.CompletedTask;
    }
}
