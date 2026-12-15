using BlackFlowSpire.Abstract.Commands;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.Integration.Adapters;
using BlackFlowSpire.Stages.Runtime;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;

namespace BlackFlowSpire.Commands;

public sealed class BlackFlowSpireDebtConsoleCmd : BlackFlowSpireConsoleCmd
{
    protected override string CommandName => "debt";
    public override string Args => "[amount]";
    public override string Description => "Enable the Blood Debt gauge or add debt in a solo forest battle.";

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        if (!CombatManager.Instance.IsInProgress || CombatManager.Instance.IsOverOrEnding ||
            CombatManager.Instance.DebugOnlyGetState() is not { Players.Count: 1 } combat ||
            !BlackFlowSpireEncounterFactory.TryGet(combat.Encounter, out _))
            return new(false, "Requires a solo forest battle.");
        int amount = 0;
        if (args.Length > 1 || args.Length == 1 && (!int.TryParse(args[0], out amount) || amount < 0))
            return new(false, $"Usage: {CmdName} {Args}");
        var gauge = BlackFlowSpireBattleGauges.Enable(combat, BloodDebtGauge.GaugeId);
        gauge.Add(amount);
        return new(true, gauge.Active ? $"Reckoning: {gauge.Remaining}" : $"Blood Debt: {gauge.Value}/{gauge.Capacity}");
    }
}
