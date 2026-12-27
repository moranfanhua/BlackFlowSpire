using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class AgnirPriest : BlackFlowSpireEnemyModel, IBattleGaugeIntent
{
    public override string SourceEnemyId => "enemy_1284_sgprst";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.AGNIR_PRIEST.name");
    public override int MinInitialHp => 68;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 65f / 30f;
    private const string Shot = "PIERCING_SHOT_MOVE";
    private const string Volley = "RECKONING_VOLLEY_MOVE";

    string IBattleGaugeIntent.GaugeId => BloodDebtGauge.GaugeId;
    string? IBattleGaugeIntent.ReplacementMove(string move, bool active) => (move, active) switch
    {
        (Shot, true) => Volley,
        (Volley, false) => Shot,
        _ => null
    };

    public override async Task AfterAddedToRoom()
    {
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<DebtCollectorPower>(context, Creature, 1, Creature, null);
        await PowerCmd.Apply<ArmorPiercingAmmoPower>(context, Creature, 3, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        Task CollectDebt()
        {
            if (Creature.IsAlive) Creature.GetPower<DebtCollectorPower>()?.Collect();
            return Task.CompletedTask;
        }

        var shot = new TargetedAttack(this, Shot, () => 8, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", 23f / 30f), afterSequence: CollectDebt);
        var volley = new TargetedAttack(this, Volley, () => 12, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Skill", 43f / 30f), targetCount: int.MaxValue, afterSequence: CollectDebt);
        var phase = new ConditionalBranchState("CHECK_DEBT");
        phase.AddState(volley, () => BloodDebtGauge.For(CombatState)?.Active == true);
        phase.AddState(shot, () => true);
        shot.FollowUpState = volley.FollowUpState = phase;
        return new MonsterMoveStateMachine([phase, shot, volley], phase);
    }
}
