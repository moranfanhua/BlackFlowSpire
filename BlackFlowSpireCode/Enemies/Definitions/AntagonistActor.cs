using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class AntagonistActor : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10099_crvln";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ANTAGONIST_ACTOR.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const string Shot = "SHOT_MOVE";
    private uint? _rivalId;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<CameraFocusPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    private bool LockRival()
    {
        _rivalId = CombatState.Enemies
            .Where(c => c.IsHittable && c.Monster is ProtagonistActor)
            .OrderBy(c => c.CombatId).FirstOrDefault()?.CombatId;
        return _rivalId.HasValue;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Fire(AttackCommand attack) => attack.WithAttackerAnim("Attack", 18f / 30f);
        var shot = SingleTargetAttack(Shot, () => 8, presentation: Fire);
        // Keep both shots on the announced rival. Losing that target must not redirect either hit.
        var duel = new TargetedAttack(this, "DUEL_MOVE", () => 5, BlackFlowSpireEnemyTargetRule.RandomPlayer,
            2, Fire, fixedTarget: () => null)
        {
            PriorityTarget = () => _rivalId is uint id ? CombatState.GetCreature(id) : null
        };
        var burst = SingleTargetAttack("BURST_MOVE", () => 5, hits: 2, presentation: Fire);
        var choose = new ConditionalBranchState("CHECK_CAMERA");
        choose.AddState(shot, () => !CameraFocusPower.InFrame(Creature));
        choose.AddState(duel, LockRival);
        choose.AddState(burst, () => true);
        shot.FollowUpState = duel.FollowUpState = burst.FollowUpState = choose;
        return new MonsterMoveStateMachine([choose, shot, duel, burst], choose);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove || NextMove.Id != Shot) return;
        if (command.SingleTarget is { IsPlayer: true, IsAlive: true } player &&
            command.Results.SelectMany(hit => hit).Any(r => r.Receiver == player && r.UnblockedDamage > 0))
            await BlackFlowSpireElementalInjuryPower.Inflict<NervousInjuryPower>(choiceContext, player, 1, Creature);
    }
}
