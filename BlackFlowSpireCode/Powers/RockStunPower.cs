using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class RockStunPower : SkipTurnPower
{
    public override LocString Title => ModLocalization.CreateLocString("POWERS.ROCK_STUN.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.ROCK_STUN.description");
}
