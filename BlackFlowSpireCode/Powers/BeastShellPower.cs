using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Combat;

[RegisterPower]
public sealed class BeastShellPower : BlackFlowSpireShellPower
{
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("POWERS.BEAST_SHELL.title");
    public override LocString Description => BlackFlowSpireLocalization.CreateLocString("POWERS.BEAST_SHELL.description");
}
