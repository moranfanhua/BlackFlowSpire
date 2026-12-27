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
public sealed class ProtagonistActor : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10098_crhro";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.PROTAGONIST_ACTOR.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const string Swing = "SWING_MOVE";
    private uint? _rivalId;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<CameraFocusPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    private bool LockRival()
    {
        _rivalId = CombatState.Enemies
            .Where(c => c.IsHittable && c.Monster is BlackFlowSpireEnemyModel { SourceEnemyId: "enemy_10099_crvln" })
            .OrderBy(c => c.CombatId).FirstOrDefault()?.CombatId;
        return _rivalId.HasValue;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void OnCamera(AttackCommand attack) => attack.WithAttackerAnim("Attack_2", 20f / 30f);
        var swing = SingleTargetAttack(Swing, () => 8,
            presentation: attack => attack.WithAttackerAnim("Attack", 13f / 30f));
        // Disable the random player fallback if the announced opponent leaves play.
        var duel = new TargetedAttack(this, "DUEL_MOVE", () => 12, BlackFlowSpireEnemyTargetRule.RandomPlayer,
            1, OnCamera, fixedTarget: () => null)
        {
            PriorityTarget = () => _rivalId is uint id ? CombatState.GetCreature(id) : null
        };
        var sweep = MultiTargetAttack("SWEEP_MOVE", () => 6, 2, OnCamera);
        var choose = new ConditionalBranchState("CHECK_CAMERA");
        choose.AddState(swing, () => !CameraFocusPower.InFrame(Creature));
        choose.AddState(duel, LockRival);
        choose.AddState(sweep, () => true);
        swing.FollowUpState = duel.FollowUpState = sweep.FollowUpState = choose;
        return new MonsterMoveStateMachine([choose, swing, duel, sweep], choose);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove || NextMove.Id != Swing) return;
        if (command.SingleTarget is { IsPlayer: true, IsAlive: true } player &&
            command.Results.SelectMany(hit => hit).Any(r => r.Receiver == player && r.UnblockedDamage > 0))
            await BlackFlowSpireElementalInjuryPower.Inflict<NervousInjuryPower>(choiceContext, player, 1, Creature);
    }
}
