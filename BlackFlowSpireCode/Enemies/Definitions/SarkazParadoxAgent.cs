using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazParadoxAgent : BlackFlowSpireEnemyModel, IEnemyAmmoReceiver
{
    public override string SourceEnemyId => "enemy_1317_wdexg";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_PARADOX_AGENT.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const string Loaded = "LOADED_SHOT_MOVE";
    private const string Basic = "BASIC_SHOT_MOVE";
    public int AmmoCapacity => 3;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<EnemyAmmoPower>(new ThrowingPlayerChoiceContext(), Creature, AmmoCapacity, Creature, null);

    public async Task SupplyAmmo(Creature source)
    {
        if (!Creature.IsAlive || Creature.GetPowerAmount<EnemyAmmoPower>() >= AmmoCapacity) return;
        await PowerCmd.Apply<EnemyAmmoPower>(new ThrowingPlayerChoiceContext(), Creature, 1, source, null);

        // External resupply changes only a pending basic shot, never the current action or a stun.
        if (!IsPerformingMove && NextMove?.Id == Basic && Creature.HasPower<EnemyAmmoPower>() &&
            MoveStateMachine?.States[Loaded] is MoveState shot)
            SetMoveImmediate(shot, forceTransition: true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shot = new TargetedAttack(this, Loaded, () => 8, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack_1", 11f / 30f),
            afterSequence: () => Creature.IsAlive && Creature.GetPower<EnemyAmmoPower>() is { } ammo
                ? PowerCmd.Decrement(ammo) : Task.CompletedTask,
            additionalIntents: [new LockIntent()]);
        var basic = SingleTargetAttack(Basic, () => 8,
            presentation: attack => attack.WithAttackerAnim("Attack_1", 11f / 30f));
        var check = new ConditionalBranchState("CHECK_AMMO");
        check.AddState(shot, () => Creature.HasPower<EnemyAmmoPower>());
        check.AddState(basic, () => true);
        shot.FollowUpState = basic.FollowUpState = check;
        return new MonsterMoveStateMachine([shot, basic, check], shot);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove || NextMove.Id != Loaded) return;
        foreach (var hit in command.Results.SelectMany(results => results))
        {
            var target = hit.Receiver;
            if (hit.UnblockedDamage <= 0 || !target.IsAlive || target.Player == null ||
                target.HasPower<EnergyLockPower>()) continue;
            await PowerCmd.Apply<EnergyLockPower>(choiceContext, target, 1, Creature, null);
        }
    }

    private sealed class LockIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.SARKAZ_PARADOX_AGENT.lock");
    }
}
