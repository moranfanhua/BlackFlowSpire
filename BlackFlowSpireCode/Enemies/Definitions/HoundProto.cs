using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HoundProto : BlackFlowSpireEnemyModel
{
    private const string Opening = "OPENING_BITE_MOVE";
    private const string Bite = "BITE_MOVE";
    private const string Flurry = "FLURRY_MOVE";
    private const string Interrupted = "INTERRUPTED_MOVE";
    private uint? _victimId;
    private Creature? Victim => CombatState.GetCreature(_victimId) is { } target &&
        (target.IsHittable || GuerrillaMiner.IsFriendlyTarget(target)) ? target : null;

    public override string SourceEnemyId => "enemy_2137_shsdgo";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HOUND_PROTO.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var opening = SingleTargetAttack(Opening, () => 6, presentation: attack =>
        {
            _victimId = attack.SingleTarget!.CombatId;
            AnimateBite(attack);
        });
        var pounce = new MoveState("POUNCE_MOVE", Pounce, new PounceIntent(this));
        var flurry = new TargetedAttack(this, Flurry, () => 3,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 3, attack =>
                attack.WithAttackerAnim(null, 0).WithHitFx("vfx/vfx_attack_slash"), fixedTarget: () => _victimId);
        var interrupted = new TargetedAttack(this, Interrupted, () => 4,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, AnimateBite, fixedTarget: () => _victimId);
        var bite = SingleTargetAttack(Bite, () => 6, presentation: AnimateBite);
        bite.FollowUpState = bite;
        opening.FollowUpState = pounce;
        pounce.FollowUpState = flurry;
        flurry.FollowUpState = interrupted.FollowUpState = bite;
        return new MonsterMoveStateMachine([opening, pounce, flurry, interrupted, bite], opening);
    }

    private static void AnimateBite(AttackCommand attack) =>
        attack.WithAttackerAnim("Attack", 20f / 30f).WithHitFx("vfx/vfx_attack_slash");

    private sealed class PounceIntent(HoundProto hound) : DebuffIntent, ILockedIntent
    {
        public Creature? LockedTarget => hound.Victim;

        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            if (hound.Victim is not { } victim) return ModLocalization.CreateLocString("UI.TARGETED_ATTACK.lost");
            var text = ModLocalization.CreateLocString("ENEMIES.HOUND_PROTO.pounce");
            text.Add("Target", victim.Name);
            return text;
        }
    }

    private async Task Pounce(IReadOnlyList<Creature> targets)
    {
        if (Victim is not { } victim) return;
        var context = new ThrowingPlayerChoiceContext();
        await CreatureCmd.TriggerAnim(Creature, "Skill_Begin", 5f / 30f);
        var attachment = await PowerCmd.Apply<HoundAttachmentPower>(context, Creature, 12, Creature, null);
        if (attachment != null) await attachment.Attach(context, victim);
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Creature || delta >= 0 || !Creature.IsAlive || IsPerformingMove ||
            Creature.GetPower<HoundAttachmentPower>() is not { } attachment) return;
        if (-delta < attachment.Amount)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), attachment, delta, Creature, null);
            return;
        }
        SetMoveImmediate((MoveState)MoveStateMachine!.States[Interrupted], forceTransition: true);
        await Detach();
    }

    private async Task Detach()
    {
        if (Creature.GetPower<HoundAttachmentPower>() is not { } attachment) return;
        await PowerCmd.Remove(attachment);
        await Cmd.CustomScaledWait(10f / 30f, 10f / 30f);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || !_victimId.HasValue || creature.CombatId != _victimId) return;
        _victimId = null;
        if (Creature.IsAlive) await Detach();
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        if (NextMove.Id == Flurry && Creature.IsAlive) await Detach();
        if (NextMove.Id is Opening or Bite or Flurry && command.SingleTarget is { } victim &&
            command.Results.SelectMany(hit => hit).Any(r => r.Receiver == victim && r.UnblockedDamage > 0))
            await BlackFlowSpireElementalInjuryPower.Inflict<RampageInjuryPower>(choiceContext, victim, 350, Creature);
        if (NextMove.Id != Opening) _victimId = null;
    }
}
