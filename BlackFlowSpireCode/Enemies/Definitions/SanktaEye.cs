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
public sealed class SanktaEye : SanktaBeast, IEnemyAmmoReceiver
{
    public override string SourceEnemyId => "enemy_10084_hlegle";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SANKTA_EYE.name");
    public override int MinInitialHp => 58;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public int AmmoCapacity => 2;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await Reload();
    }

    private Task Reload() => PowerCmd.Apply<EnemyAmmoPower>(new ThrowingPlayerChoiceContext(), Creature,
        AmmoCapacity - Creature.GetPowerAmount<EnemyAmmoPower>(), Creature, null);

    public async Task SupplyAmmo(Creature source)
    {
        if (!Creature.IsAlive || Creature.GetPowerAmount<EnemyAmmoPower>() >= AmmoCapacity) return;
        await PowerCmd.Apply<EnemyAmmoPower>(new ThrowingPlayerChoiceContext(), Creature, 1, source, null);
        if (!IsPerformingMove && NextMove?.Id == "PRAY_MOVE" &&
            MoveStateMachine?.States["SHOT_MOVE"] is MoveState shot)
            SetMoveImmediate(shot, forceTransition: true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shot = new TargetedAttack(this, "SHOT_MOVE", () => 11, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 23f / 30f),
            afterSequence: () => Creature.GetPower<EnemyAmmoPower>() is { } ammo
                ? PowerCmd.Decrement(ammo) : Task.CompletedTask);
        var pray = new MoveState("PRAY_MOVE", _ => Reload(), new PrayerIntent());
        var check = new ConditionalBranchState("CHECK_AMMO");
        check.AddState(shot, () => Creature.HasPower<EnemyAmmoPower>());
        check.AddState(pray, () => true);
        shot.FollowUpState = pray.FollowUpState = check;
        return new MonsterMoveStateMachine([shot, pray, check], shot);
    }

    private sealed class PrayerIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.SANKTA_EYE.pray");
    }
}
