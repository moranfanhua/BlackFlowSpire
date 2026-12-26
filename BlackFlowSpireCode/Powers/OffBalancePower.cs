using BlackFlowSpire.Enemies;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class OffBalancePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<SlowPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SlowPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.OFF_BALANCE.title");

    internal const int Threshold = 20;
    private int _round = -1;
    private int _damage;
    private int Limit => IsMutable && Owner?.Monster is BlackhornLulu ? BlackhornLulu.BreakThreshold : Threshold;
    public override int DisplayAmount => Math.Max(0, Limit - _damage);
    public override LocString Description
    {
        get
        {
            if (IsMutable && Owner?.Monster is ArclightCaptain)
            {
                var hint = ModLocalization.CreateLocString("ENEMIES.ARCLIGHT_CAPTAIN.balance");
                hint.Add("Remaining", DisplayAmount);
                return hint;
            }
            if (IsMutable && Owner?.Monster is WaterMaster)
            {
                var hint = ModLocalization.CreateLocString("ENEMIES.WATER_MASTER.balance");
                hint.Add("Remaining", DisplayAmount);
                return hint;
            }
            var key = (IsMutable ? Owner?.Monster : null) switch
            {
                BlackhornLulu => "wrestle",
                IcefieldGuard => "icefield",
                ArclightVanguard => "vanguard",
                Glutton => "fall",
                BlastSeeker or BlastDevotee => "interrupt",
                _ => "description"
            };
            var text = ModLocalization.CreateLocString("POWERS.OFF_BALANCE." + key);
            text.Add("Remaining", DisplayAmount);
            return text;
        }
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        ResetRound(combatState.RoundNumber);
        return Task.CompletedTask;
    }

    private void ResetRound(int round)
    {
        if (_round == round || Owner.Monster is BlackhornLulu) return;
        _round = round;
        _damage = 0;
        InvokeDisplayAmountChanged();
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || result.Receiver != Owner || !Owner.IsAlive || result.UnblockedDamage <= 0 ||
            (dealer ?? cardSource?.Owner.Creature)?.Side != CombatSide.Player) return;
        ResetRound(CombatState.RoundNumber);
        if (_damage >= Limit) return;
        _damage += result.UnblockedDamage;
        if (_damage < Limit)
        {
            InvokeDisplayAmountChanged();
            return;
        }

        var enemy = Owner;
        if (enemy.Monster is WaterMaster)
        {
            InvokeDisplayAmountChanged();
            await CreatureCmd.Stun(enemy, "SPIN_MOVE");
            return;
        }
        if (enemy.Monster is IcefieldGuard or ArclightVanguard or ArclightCaptain)
        {
            InvokeDisplayAmountChanged();
            await CreatureCmd.Damage(choiceContext, enemy, enemy.Monster is ArclightCaptain ? 12 : 8, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
            // Skip the pending move and resume the cycle at its successor.
            if (enemy.IsAlive && enemy.Monster is ArclightVanguard guard && guard.NextMove.FollowUpState is { } next)
                await CreatureCmd.Stun(enemy, next.Id);
            return;
        }
        if (enemy.Monster is BlackhornLulu lulu)
        {
            await lulu.Interrupt();
            return;
        }
        var body = enemy.GetCreatureNode()?.Visuals.Body as EnemyBody;
        var move = enemy.Monster!.NextMove.Id;
        // Consume before dealing splash damage. The falling enemy is never a player damage source.
        await PowerCmd.Remove(this);
        if (enemy.Monster is BlastDevotee)
        {
            body?.SetForm("", "Cancel");
            await CreatureCmd.Stun(enemy, "CHARGE_MOVE");
            await CreatureCmd.Damage(choiceContext, enemy, 10, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
            return;
        }
        if (enemy.Monster is BlastSeeker)
        {
            body?.SetForm("", "1_Skill_2");
            await CreatureCmd.Stun(enemy, BlastSeeker.Charge);
            return;
        }
        if (enemy.Monster is OveractingChild)
        {
            body?.SetForm("B_", "A_Trans");
            await CreatureCmd.Stun(enemy, move == "SMASH_MOVE" ? "JAB_MOVE" : "SMASH_MOVE");
            return;
        }

        body?.SetForm("Dizzy_", "Dizzy_Begin");
        await CreatureCmd.Stun(enemy, _ =>
        {
            (enemy.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("", "Dizzy_End");
            return Task.CompletedTask;
        }, move == "STOMP_MOVE" ? "POUNCE_MOVE" : "STOMP_MOVE");
        if (enemy.Block > 0) await CreatureCmd.LoseBlock(choiceContext, enemy, enemy.Block, enemy);
        var allies = enemy.CombatState!.Enemies.Where(c => c != enemy && c.IsHittable).OrderBy(c => c.CombatId).ToArray();
        if (allies.Length > 0)
            await CreatureCmd.Damage(choiceContext, allies, 10, ValueProp.Unpowered | ValueProp.Unblockable, enemy, null, null);
    }
}
