using Godot;

namespace BlackFlowSpire.Ui.Common;

internal static class DialogRing
{
    internal static Action<float> Bind(Control root, PresentationClip clip)
    {
        var ring = root.GetNode<Control>("Ring");
        var burst = root.GetNode<Control>("RingBurst");
        const string mesh = "panel_bg/group_back/ui_mesh_bg";
        return time =>
        {
            ring.SelfModulate = new(1, clip.Sample(mesh, "m_Color.g", time),
                clip.Sample(mesh, "m_Color.r", time), clip.Sample(mesh, "m_Color.a", time));

            // The single rear mesh expands for 1.34 seconds after the burst trigger.
            var t = Mathf.Clamp((time - 0.1f) / 1.34f, 0, 1);
            burst.Visible = t < 1 && clip.Sample("panel_bg/particle_behind_brust", "m_IsActive", time) > 0;
            if (!burst.Visible) return;
            burst.Scale = Vector2.One * (1 - Mathf.Pow(1 - t, 4));
            burst.SelfModulate = new(1, Mathf.Lerp(0.95f, 0.28f, t), 0.61f, 1 - t * t);
        };
    }
}
