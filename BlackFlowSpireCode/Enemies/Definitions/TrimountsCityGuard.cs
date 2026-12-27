using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TrimountsCityGuard : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1326_cbagen";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TRIMOUNTS_CITY_GUARD.name");
    public override int MinInitialHp => 46;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    // Rotate by replicated seat, including defeated players, independent of when the guard joined.
    private Creature? GravityTarget()
    {
        var seats = TargetedAttack.PlayerSeats(CombatState).ToArray();
        return seats.Length == 0 ? null : seats[Math.Max(0, CombatState.RoundNumber - 1) % seats.Length];
    }

    private static int BlockLoss(Creature target, Creature? marked) =>
        target == marked ? Math.Min(8, target.Block) : 0;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = SingleTargetAttack("STRIKE_MOVE", () => 10, presentation: attack =>
        {
            attack.WithAttackerAnim("Attack", 15f / 30f);
            attack.BeforeDamage(() =>
            {
                if (attack.SingleTarget is not { } target) return Task.CompletedTask;
                var loss = BlockLoss(target, GravityTarget());
                return loss > 0
                    ? CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), target, loss, Creature)
                    : Task.CompletedTask;
            });
        }, additionalIntents: [new GravityIntent(this)]);
        strike.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike], strike);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker == Creature && IsPerformingMove && command.SingleTarget is { IsAlive: true } target)
            await PowerCmd.Apply<FrailPower>(choiceContext, target, 1, Creature, null);
    }

    private sealed class GravityIntent(TrimountsCityGuard guard) : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var attack = guard.NextMove.Intents.OfType<AttackIntent>().First();
            if (attack is not ILockedIntent { LockedTarget: { } target } || guard.GravityTarget() is not { } marked)
                return ModLocalization.CreateLocString("UI.TARGETED_ATTACK.lost");

            var loss = BlockLoss(target, marked);
            var text = ModLocalization.CreateLocString("ENEMIES.TRIMOUNTS_CITY_GUARD.gravity");
            text.Add("Marked", marked.Name);
            text.Add("Target", target.Name);
            text.Add("Loss", loss);
            text.Add("Damage", Math.Max(0, attack.GetTotalDamage(targets, owner) - (target.Block - loss)));
            return text;
        }
    }
}
