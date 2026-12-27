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
public sealed class GangBombardierLeader : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1359_ekulsr_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GANG_BOMBARDIER_LEADER.name");
    public override int MinInitialHp => 68;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _discharged;

    public override async Task AfterAddedToRoom()
    {
        await PowerCmd.Apply<GangEnergyPower>(new ThrowingPlayerChoiceContext(), Creature, 30, Creature, null);
        if (Creature.GetPower<GangEnergyPower>() is { } energy) await energy.GainEnergy(25);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shell = new TargetedAttack(this, BlackFlowSpireGangEnemy.AttackMove, () => 12,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, a => a.WithAttackerAnim("Attack", 31f / 30f),
            afterSequence: () => Creature.GetPower<GangEnergyPower>()?.GainEnergy(_discharged ? 10 : 5)
                ?? Task.CompletedTask);
        var volley = new MoveState(BlackFlowSpireGangEnemy.OverloadMove, async _ =>
        {
            await DamageCmd.Attack(9).WithHitCount(2).FromMonster(this)
                .WithAttackerAnim("Attack", 31f / 30f).OnlyPlayAnimOnce().Execute(null);
            _discharged = true;
            Creature.GetPower<GangEnergyPower>()?.Discharge();
        }, new MultiAttackIntent(9, 2));
        var check = new ConditionalBranchState("CHECK_ENERGY");
        check.AddState(volley, () => Creature.GetPower<GangEnergyPower>()?.Full == true);
        check.AddState(shell, () => true);
        shell.FollowUpState = volley.FollowUpState = check;
        return new MonsterMoveStateMachine([shell, volley, check], shell);
    }
}
