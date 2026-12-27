using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class PathfinderDemolisher : BlackFlowSpireEnemyModel, IEnemyAmmoReceiver
{
    public override string SourceEnemyId => "enemy_1216_cansld";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.PATHFINDER_DEMOLISHER.name");
    public override int MinInitialHp => 54;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const string Shell = "SHELL_MOVE";
    private const string Melee = "MELEE_MOVE";
    public int AmmoCapacity => 2;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<EnemyAmmoPower>(new ThrowingPlayerChoiceContext(), Creature, AmmoCapacity, Creature, null);

    public async Task SupplyAmmo(Creature source)
    {
        if (!Creature.IsAlive || Creature.GetPowerAmount<EnemyAmmoPower>() >= AmmoCapacity) return;
        await PowerCmd.Apply<EnemyAmmoPower>(new ThrowingPlayerChoiceContext(), Creature, 1, source, null);

        // External resupply changes only a pending melee attack, never the current action or a stun.
        if (!IsPerformingMove && NextMove?.Id == Melee && Creature.HasPower<EnemyAmmoPower>() &&
            MoveStateMachine?.States[Shell] is MoveState shot)
            SetMoveImmediate(shot, forceTransition: true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shot = new TargetedAttack(this, Shell, () => 12, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack_B", 40f / 30f), splashDamage: () => 5,
            afterSequence: () => Creature.IsAlive && Creature.GetPower<EnemyAmmoPower>() is { } ammo
                ? PowerCmd.Decrement(ammo) : Task.CompletedTask);
        var melee = SingleTargetAttack(Melee, () => 8,
            presentation: attack => attack.WithAttackerAnim("Attack_A", 25f / 30f));
        var check = new ConditionalBranchState("CHECK_AMMO");
        check.AddState(shot, () => Creature.HasPower<EnemyAmmoPower>());
        check.AddState(melee, () => true);
        shot.FollowUpState = melee.FollowUpState = check;
        return new MonsterMoveStateMachine([shot, melee, check], shot);
    }
}
