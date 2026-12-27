using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class IcefieldBerserker : FrostHunter
{
    public override string SourceEnemyId => "enemy_1193_krgbsk";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ICEFIELD_BERSERKER.name");
    public override int MinInitialHp => 70;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override int BaseDamage => 16;
    protected override int FrozenBonus => 8;
    protected override int AttackFrame => 27;
    private bool _guarded;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<PolarResistancePower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (_guarded || creature != Creature || delta >= 0 || !creature.IsAlive ||
            creature.CurrentHp * 2 > creature.MaxHp) return Task.CompletedTask;
        _guarded = true;
        return CreatureCmd.GainBlock(creature, 10, ValueProp.Unpowered, null);
    }
}
