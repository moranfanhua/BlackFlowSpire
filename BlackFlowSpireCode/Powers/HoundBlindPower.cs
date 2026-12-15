using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class HoundBlindPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => "res://BlackFlowSpire/Images/Collectibles/rogue_6_relic_fight_29.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("POWERS.HOUND_BLIND.title");
    public override LocString Description => BlackFlowSpireLocalization.CreateLocString("POWERS.HOUND_BLIND.description");

    // HitCountVar also calls ModifyAttackHitCount during previews. Only roll for executing attacks.
    private readonly HashSet<AttackCommand> _pending = [];

    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker == Owner) _pending.Add(command);
        return Task.CompletedTask;
    }

    public override int ModifyAttackHitCount(AttackCommand attack, int hitCount)
    {
        if (!_pending.Remove(attack) || Owner.Player is not { } player) return hitCount;
        // enemy_2137_shsdgo Jump: physical and magical hit rate both -0.8.
        var landed = 0;
        for (var i = 0; i < hitCount; i++)
            if (player.RunState.Rng.CombatTargets.NextInt(100) < 20) landed++;
        if (landed < hitCount) Flash();
        return landed;
    }
}
