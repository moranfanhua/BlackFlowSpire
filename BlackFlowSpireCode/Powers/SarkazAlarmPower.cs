using BlackFlowSpire.Enemies.Definitions;
using MegaCrit.Sts2.Core.Combat;
using System.Runtime.CompilerServices;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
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
public sealed class SarkazAlarmPower : ModPowerTemplate
{
    private static readonly ConditionalWeakTable<ICombatState, object> Alarms = new();
    internal static bool HasSounded(ICombatState combat) => Alarms.TryGetValue(combat, out _);

    private bool _triggered;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => SarkazVisuals.Directory + "enemy_04.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.SARKAZ_ALARM.title");
    public override LocString Description => ModLocalization.CreateLocString(IsMutable && Owner?.Monster is SarkazSentinelLeader
        ? "POWERS.SARKAZ_LEADER_ALARM.description" : "POWERS.SARKAZ_ALARM.description");

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || _triggered || !Owner.IsAlive || result.UnblockedDamage <= 0) return;
        _triggered = true;
        Flash();
        (Owner.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Skill_", "Skill");
        await Cmd.CustomScaledWait(12f / 30f, 12f / 30f);
        if (Owner.CombatState is not { } combat) return;
        Alarms.GetOrCreateValue(combat);
        var leader = Owner.Monster as SarkazSentinelLeader;
        leader?.StartAttacking();
        SarkazVisuals.Alarm(Owner);
        var allies = combat.Enemies.Where(c => c.IsAlive).OrderBy(c => c.CombatId).ToArray();
        foreach (var ally in allies)
            if (ally.GetPower<BlackFlowSpireStandbyPower>() is { } standby) await standby.Wake();
        await PowerCmd.Apply<StrengthPower>(choiceContext, allies, leader == null ? 2 : 3, Owner, null);
        foreach (var ally in allies)
            if (ally.IsAlive) await CreatureCmd.GainBlock(ally, leader == null ? 6 : 9, ValueProp.Unpowered, null);
        await PowerCmd.Remove(this);
    }
}
