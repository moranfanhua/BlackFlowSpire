using Godot;

namespace BlackFlowSpire.Ui.Common;

internal static class BlackFlowSpireToast
{
    internal static void Show(Node owner, string message, bool overloaded = false, Texture2D? part = null)
    {
        if (!GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree()) return;
        var toast = owner.GetNodeOrNull<CanvasLayer>("BlackFlowSpireCommonToast");
        if (toast == null || toast.IsQueuedForDeletion())
        {
            if (toast != null) owner.RemoveChild(toast);
            toast = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Ui/BlackFlowSpireCommonToast.tscn").Instantiate<CanvasLayer>();
            owner.AddChild(toast);
        }
        toast.Call("present", message, overloaded, part is null ? default(Variant) : part);
    }
}
