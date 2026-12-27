using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class HeterogeneousShellPower : BlackFlowSpireShellPower
{
    public override LocString Title => ModLocalization.CreateLocString("POWERS.HETEROGENEOUS_SHELL.title");
    public override LocString Description => ModLocalization.CreateLocString(
        IsMutable && Owner?.Monster is HeterogeneousSlugAlpha ? "POWERS.HETEROGENEOUS_SHELL.alpha" : "POWERS.HETEROGENEOUS_SHELL.description");

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (!Owner.IsAlive || command.Attacker is not { IsAlive: true } attacker || attacker.Side == Owner.Side ||
            !command.Results.SelectMany(hit => hit).Any(result => result.Receiver == Owner)) return;
        Flash();
        HeterogeneousSlug.PlayEffect(attacker, "Counter");
        // One blockable damage event per attack command, never another attack command.
        await CreatureCmd.Damage(choiceContext, attacker, Owner.Monster is ShelledSlug slug ? slug.CounterDamage : 2, ValueProp.Unpowered, Owner, null, null);
    }
}
