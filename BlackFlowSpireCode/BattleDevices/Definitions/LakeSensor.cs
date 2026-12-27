using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies.Definitions;
using MegaCrit.Sts2.Core.Combat;

namespace BlackFlowSpire.BattleDevices.Definitions;

public sealed class LakeSensor : BlackFlowSpireBattleDevice
{
    public override string Id => "LAKE_SENSOR";
    public override string SourceDeviceId => "trap_005_sensor";

    // Decide on the player turn, after the enemy move roll, so the new intent stays visible.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ICombatState, LakeSensor> Active = new();
    private int _round = -1;
    private int _next;

    internal override Task Deploy(ICombatState combat)
    {
        Active.GetValue(combat, _ => this);
        return Task.CompletedTask;
    }

    internal static bool Scan(ICombatState combat)
    {
        if (!Active.TryGetValue(combat, out var sensor)) return false;
        if (sensor._round == combat.RoundNumber) return true;
        var targets = combat.Enemies.Where(c => c.IsAlive).OrderBy(c => c.CombatId)
            .Select(c => c.Monster).OfType<HiddenPerformer>().Where(p => p.Concealed).ToArray();
        if (targets.Length > 0)
        {
            sensor._round = combat.RoundNumber;
            targets[sensor._next++ % targets.Length].Reveal();
        }
        return true;
    }

    protected override Task Activate(ICombatState combat) => Task.CompletedTask;
}
