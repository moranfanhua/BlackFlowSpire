using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class BeastShellPower : BlackFlowSpireShellPower
{
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("POWERS.BEAST_SHELL.title");
    public override LocString Description => BlackFlowSpireLocalization.CreateLocString("POWERS.BEAST_SHELL.description");
}
