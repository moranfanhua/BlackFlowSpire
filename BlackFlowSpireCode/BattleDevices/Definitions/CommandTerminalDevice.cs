using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Integration.Patches.Combat;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;

namespace BlackFlowSpire.BattleDevices.Definitions;

public sealed class CommandTerminalDevice : BlackFlowSpireBattleDevice
{
    public override string Id => "COMMAND_TERMINAL";
    public override string SourceDeviceId => "trap_008_farm";

    internal override async Task Deploy(ICombatState combat)
    {
        if (combat.Enemies.Any(c => c.Monster is CommandTerminal)) return;
        await CreatureCmd.Add(ModelDb.Monster<CommandTerminal>().ToMutable(), combat);
        BlackFlowSpireBattleWaveLayoutPatch.ArrangeAfterSummon(combat);
    }

    protected override Task Activate(ICombatState combat) => Task.CompletedTask;
}
