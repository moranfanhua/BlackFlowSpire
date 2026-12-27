using BlackFlowSpire.BattleEnvironments.Definitions;
using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SpringDrifter : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1346_ynshp";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SPRING_DRIFTER.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool Paired => CombatState.Enemies.Any(c => c.IsAlive && c.Monster is HotSpringTroublemaker);
    private bool _searching = true;

    public override bool ShouldAllowTargeting(Creature target) => target != Creature || !_searching || !Paired;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var join = new MoveState("PAIR_MOVE", _ =>
        {
            _searching = false;
            if (Paired) MagentaSteam.Release(CombatState);
            return Task.CompletedTask;
        }, new BuffIntent());
        var bump = SingleTargetAttack("BUMP_MOVE", () => 10, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        join.FollowUpState = bump.FollowUpState = bump;
        return new MonsterMoveStateMachine([join, bump], join);
    }

    public override Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker == Creature && Paired) MagentaSteam.Release(CombatState);
        return Task.CompletedTask;
    }
}
