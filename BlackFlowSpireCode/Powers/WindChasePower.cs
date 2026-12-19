using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class WindChasePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<EnragePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<EnragePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.WIND_CHASE.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.WIND_CHASE.description");

    private int _lastRound = -1;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.Monster is not WindHunter hunter || !Owner.IsAlive ||
            !props.IsPoweredAttack() || dealer is not { Side: CombatSide.Player } ||
            _lastRound == CombatState.RoundNumber || !hunter.TryBlink(dealer)) return;
        _lastRound = CombatState.RoundNumber;
        Flash();
        await hunter.PlayBlink(dealer);
    }
}
