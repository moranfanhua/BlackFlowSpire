using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlackFlowSpire.Enemies.Definitions;

public abstract class TiacauhDuelist : BlackFlowSpireEnemyModel
{
    protected abstract int StrikeDamage { get; }
    protected abstract int StrikeCount { get; }
    private uint? _opponent;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var challenge = new MoveState("CHALLENGE_MOVE", _ => Challenge(), new ChallengeIntent());
        var duel = new TargetedAttack(this, "DUEL_MOVE", () => StrikeDamage,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, StrikeCount,
            attack => attack.WithAttackerAnim("Attack", 32f / 30f),
            fixedTarget: () => _opponent, afterSequence: EndDuel);
        challenge.FollowUpState = duel;
        duel.FollowUpState = challenge;
        return new MonsterMoveStateMachine([challenge, duel], challenge);
    }

    private async Task Challenge()
    {
        var target = CombatState.PlayerCreatures.Where(c => c.IsHittable)
            .OrderByDescending(c => c.Block).ThenBy(c => c.CombatId).FirstOrDefault();
        _opponent = target?.CombatId;
        if (target == null) return;
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<DuelPower>(context, Creature, 1, target, null);
        await PowerCmd.Apply<VulnerablePower>(context, target, 1, Creature, null);
        bool alreadyVulnerable = Creature.HasPower<VulnerablePower>();
        var vulnerable = await PowerCmd.Apply<VulnerablePower>(context, Creature, 1, Creature, null);
        // Native Vulnerable ticks at enemy turn end. Preserve a fresh self-application through the next player turn.
        if (!alreadyVulnerable && vulnerable != null) vulnerable.SkipNextDurationTick = true;
    }

    private async Task EndDuel()
    {
        _opponent = null;
        if (Creature.IsAlive) await PowerCmd.Remove<DuelPower>(Creature);
    }

    private sealed class ChallengeIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.TIACAUH_CHALLENGER.challenge");
    }
}
