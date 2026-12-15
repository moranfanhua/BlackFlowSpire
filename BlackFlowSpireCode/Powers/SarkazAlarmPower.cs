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
    private bool _triggered;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => SarkazVisuals.Directory + "enemy_04.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("POWERS.SARKAZ_ALARM.title");
    public override LocString Description => BlackFlowSpireLocalization.CreateLocString("POWERS.SARKAZ_ALARM.description");

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || _triggered || !Owner.IsAlive || result.UnblockedDamage <= 0) return;
        _triggered = true;
        Flash();
        (Owner.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Skill_", "Skill");
        await Cmd.CustomScaledWait(12f / 30f, 12f / 30f);
        if (Owner.CombatState is not { } combat) return;
        SarkazVisuals.Alarm(Owner);
        var allies = combat.Enemies.Where(c => c.IsAlive).OrderBy(c => c.CombatId).ToArray();
        foreach (var ally in allies)
            if (ally.GetPower<BlackFlowSpireStandbyPower>() is { } standby) await standby.Wake();
        await PowerCmd.Apply<StrengthPower>(choiceContext, allies, 2, Owner, null);
        foreach (var ally in allies)
            if (ally.IsAlive) await CreatureCmd.GainBlock(ally, 6, ValueProp.Unpowered, null);
        await PowerCmd.Remove(this);
    }
}
