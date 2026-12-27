using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlackFlowSpire.BattleDevices.Definitions;

public sealed class WitheredBranch : BlackFlowSpireBattleDevice
{
    public override string Id => "WITHERED_BRANCH";
    public override string SourceDeviceId => "trap_086_larva";

    internal override async Task Deploy(ICombatState combat)
    {
        foreach (var enemy in combat.Enemies.Where(c => c.Monster is SarkazReserve).ToArray())
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), enemy, 2, enemy, null);
    }

    protected override async Task Activate(ICombatState combat)
    {
        BattleWaves.Signal(combat, Id);
        foreach (var enemy in combat.Enemies.Where(c => c.IsAlive && c.Monster is SarkazReserve &&
                     !c.HasPower<SarkazStandbyPower>()).ToArray())
            await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), enemy, Slot.Damage,
                ValueProp.Unpowered | ValueProp.Unblockable, null, null);
    }
}
