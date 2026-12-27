using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Cards;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.BattleEnvironments.Definitions;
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
public sealed class ShadowCleaner : BlackFlowSpireEnemyModel, IBattleGaugeIntent
{
    public override string SourceEnemyId => "enemy_1283_sgkill_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SHADOW_CLEANER.name");
    public override int MinInitialHp => 54;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    string IBattleGaugeIntent.GaugeId => BloodDebtGauge.GaugeId;
    private bool _hidden;

    internal bool Concealed => _hidden;
    public override bool ShouldAllowTargeting(Creature target) =>
        target != Creature || !_hidden || !Concealment.HasCover(CombatState);

    string? IBattleGaugeIntent.ReplacementMove(string move, bool active) => (move, active) switch
    {
        ("STAB_MOVE", true) => "EXECUTE_MOVE",
        ("EXECUTE_MOVE", false) => "STAB_MOVE",
        _ => null
    };

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hide = new MoveState("HIDE_MOVE", _ =>
        {
            _hidden = true;
            return Task.CompletedTask;
        }, new BuffIntent());
        var stab = SingleTargetAttack("STAB_MOVE", () => 14, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var execute = SingleTargetAttack("EXECUTE_MOVE", () => 9, hits: 2, presentation: a => a.WithAttackerAnim("Attack", 0.35f), additionalIntents: [new DebuffIntent()]);
        var check = new ConditionalBranchState("RECKONING");
        check.AddState(execute, () => BloodDebtGauge.For(CombatState)?.Active == true);
        check.AddState(stab, () => true);
        hide.FollowUpState = check;
        stab.FollowUpState = execute.FollowUpState = hide;
        return new MonsterMoveStateMachine([hide, check, stab, execute], hide);
    }

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker != Creature) return;
        _hidden = false;
        if (NextMove.Id == "EXECUTE_MOVE" && command.SingleTarget is { IsAlive: true } victim)
            await PowerCmd.Apply<WeakPower>(context, victim, 1, Creature, null);
    }
}
