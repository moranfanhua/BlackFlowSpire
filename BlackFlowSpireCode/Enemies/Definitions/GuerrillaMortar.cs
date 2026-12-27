using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class GuerrillaMortar : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1082_soticn";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GUERRILLA_MORTAR.name");
    public override int MinInitialHp => 44;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Shell = "SHELL_MOVE";
    private const string Reload = "RELOAD_MOVE";
    private bool Empowered => Creature.GetPowerAmount<StrengthPower>() > 0;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shell = AdjacentSplashAttack(Shell, () => 12, () => 4,
            attack => JungleVisuals.Attack(attack, 16, "Blast", "Launch"));
        var reload = new MoveState(Reload, _ => Task.CompletedTask, new SleepIntent());
        var cycle = new ConditionalBranchState("CHECK_RELOAD");
        cycle.AddState(shell, () => Empowered);
        cycle.AddState(reload, () => true);
        shell.FollowUpState = cycle;
        reload.FollowUpState = shell;
        return new MonsterMoveStateMachine([shell, reload, cycle], shell);
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power is StrengthPower && power.Owner == Creature && Creature.IsAlive && Empowered &&
            MoveStateMachine?.States[Shell] is MoveState shell && NextMove?.Id == Reload)
            SetMoveImmediate(shell, forceTransition: true);
        return Task.CompletedTask;
    }
}
