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
public sealed class EliteSanctumSwordsman : BlackFlowSpireEnemyModel, IEnemyAmmoReceiver
{
    public override string SourceEnemyId => "enemy_10087_hlchgr_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ELITE_SANCTUM_SWORDSMAN.name");
    public override int MinInitialHp => 64;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public int AmmoCapacity => 7;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<EnemyAmmoPower>(new ThrowingPlayerChoiceContext(), Creature, 3, Creature, null);

    public Task SupplyAmmo(Creature source) =>
        Creature.IsAlive && Creature.GetPowerAmount<EnemyAmmoPower>() < AmmoCapacity
            ? PowerCmd.Apply<EnemyAmmoPower>(new ThrowingPlayerChoiceContext(), Creature, 1, source, null)
            : Task.CompletedTask;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash = SingleTargetAttack("SLASH_MOVE", () => 9,
            presentation: a => a.WithAttackerAnim("Attack", 13f / 30f),
            additionalIntents: [new GrowthIntent()]);
        slash.FollowUpState = slash;
        return new MonsterMoveStateMachine([slash], slash);
    }

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove || !Creature.IsAlive ||
            Creature.GetPower<EnemyAmmoPower>() is not { Amount: > 0 } ammo) return;
        await PowerCmd.Decrement(ammo);
        if (Creature.IsAlive) await PowerCmd.Apply<StrengthPower>(context, Creature, 2, Creature, null);
    }

    private sealed class GrowthIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.ELITE_SANCTUM_SWORDSMAN.growth");
    }
}
