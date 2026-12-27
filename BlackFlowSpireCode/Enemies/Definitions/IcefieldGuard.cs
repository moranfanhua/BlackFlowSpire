using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class IcefieldGuard : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1191_krgrg";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ICEFIELD_GUARD.name");
    public override int MinInitialHp => 50;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 74f / 30f;
    private bool _exploded;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<OffBalancePower>(new ThrowingPlayerChoiceContext(), Creature, OffBalancePower.Threshold, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = SingleTargetAttack("COLD_STRIKE_MOVE", () => 10,
            presentation: attack => attack.WithAttackerAnim("Attack", 29f / 30f), additionalIntents: [new ColdPower.ChillIntent()]);
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 12, ValueProp.Unpowered, null),
            new DefendIntent());
        strike.FollowUpState = guard;
        guard.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike, guard], strike);
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command) =>
        command.Attacker == Creature && IsPerformingMove
            ? ColdPower.ChillTargets(choiceContext, command, Creature) : Task.CompletedTask;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented || _exploded) return;
        _exploded = true;
        var targets = CombatState.Creatures.Where(c => c != creature && c.IsHittable)
            .OrderBy(c => c.CombatId).ToArray();
        await Cmd.CustomScaledWait(0.25f, 37f / 30f);
        // The native damage command rejects dead dealers.
        await CreatureCmd.Damage(choiceContext, targets, 8, ValueProp.Unpowered, null, null, null);
        foreach (var player in targets.Where(c => c.IsPlayer && c.IsAlive && !c.HasPower<FrozenPower>()))
            await PowerCmd.Apply<ColdPower>(choiceContext, player, 1, creature, null);
    }
}
