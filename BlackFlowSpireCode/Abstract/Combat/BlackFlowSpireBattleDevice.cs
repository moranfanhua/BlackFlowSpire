using BlackFlowSpire.Stages;
using Godot;
using MegaCrit.Sts2.Core.Combat;

namespace BlackFlowSpire.Abstract.Combat;

/// <summary>One instance per slot per combat. Visuals are optional and must never determine game state.</summary>
public abstract class BlackFlowSpireBattleDevice
{
    public abstract string Id { get; }
    public abstract string SourceDeviceId { get; }
    protected BlackFlowSpireBattleDeviceSlot Slot { get; private set; } = null!;
    protected Control? View { get; private set; }
    private int _lastRound;

    internal void Start(BlackFlowSpireBattleDeviceSlot slot, Control? parent, int round)
    {
        Slot = slot;
        if (parent == null) return;
        var view = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Name = Id };
        parent.AddChild(view);
        view.AnchorLeft = view.AnchorRight = slot.X;
        view.AnchorTop = view.AnchorBottom = slot.Y;
        View = view;
        BuildVisual(view);
        UpdatePreview(slot.RoundsUntil(round));
    }

    internal async Task EndRound(ICombatState combat)
    {
        var round = combat.RoundNumber;
        if (round <= _lastRound) return;
        _lastRound = round;
        if (Slot.RoundsUntil(round) == 0) await Activate(combat);
        if (GodotObject.IsInstanceValid(View)) UpdatePreview(Slot.RoundsUntil(round + 1));
    }

    internal void Stop()
    {
        if (GodotObject.IsInstanceValid(View)) View!.QueueFree();
        View = null;
    }

    protected virtual void BuildVisual(Control view) { }
    internal virtual Task Deploy(ICombatState combat) => Task.CompletedTask;
    protected virtual void UpdatePreview(int roundsUntil) { }
    protected abstract Task Activate(ICombatState combat);
}
