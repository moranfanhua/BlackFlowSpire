using System.Runtime.CompilerServices;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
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
public sealed class EndpointPower : ModPowerTemplate
{
    private const int Capacity = 3;
    private sealed class Defense
    {
        public int Remaining = Capacity;
    }

    // The first wave can leave no creatures behind. Keep the shared counter on the combat.
    private static readonly ConditionalWeakTable<ICombatState, Defense> Defenses = new();
    internal static int Remaining(ICombatState combat) =>
        Defenses.TryGetValue(combat, out var defense) ? defense.Remaining : Capacity;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<SlowPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SlowPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.ENDPOINT.title");
    public override LocString Description
    {
        get
        {
            var owner = IsMutable ? Owner : null;
            var text = ModLocalization.CreateLocString("POWERS.ENDPOINT.description");
            text.Add("Route", owner?.Monster switch
            {
                CabbageSeed => "A",
                WindHunter => "B",
                SarkazLancer or SarkazLancerLeader => "C",
                WaterSage => "D",
                _ => "–"
            });
            text.Add("Steps", owner == null ? 3 : Amount);
            text.Add("Life", owner?.CombatState is { } combat ? Remaining(combat) : Capacity);
            return text;
        }
    }

    internal async Task Advance()
    {
        var enemy = Owner;
        if (!enemy.IsAlive || enemy.CombatState is not { } combat || !enemy.Powers.Contains(this)) return;
        if (Amount > 1)
        {
            await PowerCmd.Decrement(this);
            return;
        }

        var defense = Defenses.GetOrCreateValue(combat);
        defense.Remaining--;
        await CreatureCmd.Escape(enemy);
        if (defense.Remaining != 0) return;
        defense.Remaining = Capacity;
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), combat.PlayerCreatures.Where(c => c.IsAlive).ToArray(),
            12, ValueProp.Unpowered, null, null, null);
    }
}
