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
public sealed class EliteSanctumSniper : BlackFlowSpireEnemyModel, IEnemyAmmoReceiver
{
    public override string SourceEnemyId => "enemy_10088_hlsnip_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ELITE_SANCTUM_SNIPER.name");
    public override int MinInitialHp => 50;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 34f / 30f;

    private const string Snipe = "SNIPE_MOVE";
    private const string Reload = "RELOAD_MOVE";
    public int AmmoCapacity => 1;

    public override Task AfterAddedToRoom() => SupplyAmmo(Creature);

    public async Task SupplyAmmo(Creature source)
    {
        if (!Creature.IsAlive || Creature.GetPowerAmount<EnemyAmmoPower>() >= AmmoCapacity) return;
        await PowerCmd.Apply<EnemyAmmoPower>(new ThrowingPlayerChoiceContext(), Creature, 1, source, null);

        // External resupply changes only a pending reload, never the current action or a stun.
        if (!IsPerformingMove && NextMove?.Id == Reload && Creature.HasPower<EnemyAmmoPower>() &&
            MoveStateMachine?.States[Snipe] is MoveState shot)
            SetMoveImmediate(shot, forceTransition: true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shot = new TargetedAttack(this, Snipe, () => 19, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", 19f / 30f),
            afterSequence: () => Creature.IsAlive && Creature.GetPower<EnemyAmmoPower>() is { } ammo
                ? PowerCmd.Decrement(ammo) : Task.CompletedTask);
        var reload = new MoveState(Reload, async _ =>
        {
            await CreatureCmd.TriggerAnim(Creature, "Skill_Start", 16f / 30f);
            await CreatureCmd.TriggerAnim(Creature, "Skill_Loop", 0.4f);
            await CreatureCmd.TriggerAnim(Creature, "Skill_End", 33f / 30f);
            await CreatureCmd.GainBlock(Creature, 6, ValueProp.Unpowered, null);
            await SupplyAmmo(Creature);
        }, new ReloadIntent());
        var check = new ConditionalBranchState("CHECK_AMMO");
        check.AddState(shot, () => Creature.HasPower<EnemyAmmoPower>());
        check.AddState(reload, () => true);
        shot.FollowUpState = reload.FollowUpState = check;
        return new MonsterMoveStateMachine([shot, reload, check], shot);
    }

    private sealed class ReloadIntent : DefendIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.ELITE_SANCTUM_SNIPER.reload");
    }
}
