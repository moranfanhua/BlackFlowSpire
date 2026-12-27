using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Integration.Patches.Combat;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;

namespace BlackFlowSpire.BattleDevices.Definitions;

public sealed class SteamBottleDevice : BlackFlowSpireBattleDevice
{
    public override string Id => "STEAM_BOTTLE";
    public override string SourceDeviceId => "trap_123_stmbot";

    internal override async Task Deploy(ICombatState combat)
    {
        if (combat.Enemies.Any(c => c.Monster is SteamBottle)) return;
        await CreatureCmd.Add(ModelDb.Monster<SteamBottle>().ToMutable(), combat);
        BlackFlowSpireBattleWaveLayoutPatch.ArrangeAfterSummon(combat);
    }

    protected override Task Activate(ICombatState combat) => Task.CompletedTask;
}
