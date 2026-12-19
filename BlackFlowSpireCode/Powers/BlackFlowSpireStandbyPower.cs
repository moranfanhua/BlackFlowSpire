using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

/// <summary>Standby belongs to the combatant, including when its move set is borrowed.</summary>
public abstract class BlackFlowSpireStandbyPower : ModPowerTemplate
{
    public sealed override PowerType Type => PowerType.Buff;
    public sealed override PowerStackType StackType => PowerStackType.Single;
    protected abstract string OpeningMoveId { get; }

    protected virtual bool WakeOnHpLoss => true;

    public sealed override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource) =>
        WakeOnHpLoss && target == Owner && result.UnblockedDamage > 0 ? Wake() : Task.CompletedTask;

    public async Task Wake()
    {
        if (!Owner.IsAlive || !Owner.Powers.Contains(this) || Owner.Monster is not { } monster ||
            monster.MoveStateMachine?.States.GetValueOrDefault(OpeningMoveId) is not MoveState opening) return;
        monster.SetMoveImmediate(opening, forceTransition: true);
        await PowerCmd.Remove(this);
    }
}
