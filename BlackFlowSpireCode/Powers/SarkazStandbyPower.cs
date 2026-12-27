using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class SarkazStandbyPower : BlackFlowSpireStandbyPower
{
    protected override string OpeningMoveId => Owner.Monster is SarkazHexer or SarkazGrudgebearer ? SarkazHexer.Curse : SarkazMagicSwordsman.Slash;
    public override string CustomIconPath => SarkazVisuals.Directory + "enemy_01.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.SARKAZ_STANDBY.title");
    public override LocString Description => ModLocalization.CreateLocString(IsMutable && Owner?.Monster is SarkazReserve
        ? "POWERS.SARKAZ_RESERVE.description" : "POWERS.SARKAZ_STANDBY.description");

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.IsAlive && oldOwner.Monster?.NextMove.Id == OpeningMoveId &&
            oldOwner.GetCreatureNode()?.Visuals is { } visuals)
        {
            SarkazVisuals.SetEye(visuals, awake: true);
            if (oldOwner.Monster is (SarkazHexer or SarkazGrudgebearer) && visuals.Body is EnemyBody body)
                body.SetForm("Skill_", "Skill_Begin");
        }
        return Task.CompletedTask;
    }
}
