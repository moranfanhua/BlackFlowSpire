using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class GangEnergyPower : ModPowerTemplate, IEnemyEnergyReceiver
{
    // Keep the power at zero energy so external sources can still charge the owner.
    // Amount stores capacity. The displayed counter belongs to this creature, including disguises.
    private int _energy;
    public override int DisplayAmount => _energy;
    internal bool Full => _energy >= Amount;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<HighVoltagePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<HighVoltagePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.GANG_ENERGY.title");
    public override LocString Description
    {
        get
        {
            var actor = IsMutable ? Owner?.Monster : null;
            var key = (actor is HollowPlant plant ? plant.ActiveDisguise : actor) switch
            {
                GangThug => "thug",
                GangShooter => "shooter",
                GangAxeman => "axeman",
                _ => "description"
            };
            var text = ModLocalization.CreateLocString("POWERS.GANG_ENERGY." + key);
            text.Add("Energy", DisplayAmount);
            text.Add("Capacity", IsMutable ? Amount : 20);
            return text;
        }
    }

    public Task GainEnergy(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        SetEnergy(_energy + Math.Min(amount, Amount - _energy));
        return Task.CompletedTask;
    }

    internal int Drain(int amount)
    {
        int taken = Math.Min(amount, _energy);
        SetEnergy(_energy - taken);
        return taken;
    }

    internal void Discharge() => SetEnergy(0);

    private void SetEnergy(int value)
    {
        if (_energy == value) return;
        bool wasFull = Full;
        _energy = value;
        InvokeDisplayAmountChanged();
        // Other units can fill or drain this meter after the intent has been rolled.
        // During our own action the normal state-machine transition handles the next move.
        if (Full == wasFull || Owner.Monster is not { IsPerformingMove: false } actor ||
            actor.NextMove.Id is not (BlackFlowSpireGangEnemy.AttackMove or BlackFlowSpireGangEnemy.OverloadMove)) return;
        string id = Full ? BlackFlowSpireGangEnemy.OverloadMove : BlackFlowSpireGangEnemy.AttackMove;
        if (actor.NextMove.Id != id && actor.MoveStateMachine?.States.GetValueOrDefault(id) is MoveState move)
            actor.SetMoveImmediate(move, forceTransition: true);
    }
}
