using BlackFlowSpire.Enemies;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Combat;

[RegisterPower]
public sealed class SarkazStandbyPower : BlackFlowSpireStandbyPower
{
    protected override string OpeningMoveId => SarkazMagicSwordsman.Slash;
    public override string CustomIconPath => SarkazVisuals.Directory + "enemy_01.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("POWERS.SARKAZ_STANDBY.title");
    public override LocString Description => BlackFlowSpireLocalization.CreateLocString("POWERS.SARKAZ_STANDBY.description");

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.IsAlive && oldOwner.Monster?.NextMove.Id == OpeningMoveId &&
            oldOwner.GetCreatureNode()?.Visuals is { } visuals)
            SarkazVisuals.SetEye(visuals, awake: true);
        return Task.CompletedTask;
    }
}
