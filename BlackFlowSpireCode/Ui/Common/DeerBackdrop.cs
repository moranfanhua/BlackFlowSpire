using BlackFlowSpire.Map.Presentation;
using Godot;

namespace BlackFlowSpire.Ui.Common;

internal static class DeerBackdrop
{
    public static Action<float> Bind(Control root, PresentationClip clip)
    {
        var grain = root.GetNode<Control>("Grain");
        var sampleRing = DialogRing.Bind(root, clip);
        var dust = root.GetNode<Node2D>("Dust");
        var figures = Enumerable.Range(1, 8).Select(i =>
        {
            var body = root.GetNode<Control>($"Body{i}");
            var group = i <= 3 ? "front" : "behind";
            return (Body: body, Origin: body.Position, Heart: body.GetNode<Control>("Heart"),
                Back: root.GetNode<Control>($"Back{i}"), Path: $"panel_bg/group_deer_{group}/root_deer_{i}");
        }).ToArray();
        return time =>
        {
            float Sample(string path, string channel) => clip.Sample(path, channel, time);
            const string mesh = "panel_bg/group_back/ui_mesh_bg";
            sampleRing(time);
            dust.Modulate = new(Colors.White, Sample("panel_bg/partcle_front_loop_ctrl", "m_Alpha"));
            grain.Modulate = new(Colors.White, Sample(mesh, "m_Color.a"));
            foreach (var f in figures)
            {
                var body = f.Path + "/body";
                var heart = body + "/heart";
                f.Back.SelfModulate = new(1, Sample(f.Path + "/back", "m_Color.g"), 0, Sample(f.Path + "/back", "m_Color.a"));
                f.Body.Position = f.Origin + new Vector2(Sample(body, "m_AnchoredPosition.x"), -Sample(body, "m_AnchoredPosition.y"));
                f.Body.SelfModulate = new(Sample(body, "m_Color.r"), Sample(body, "m_Color.g"), 0);
                f.Heart.SelfModulate = new(Sample(heart, "m_Color.r"), Sample(heart, "m_Color.g"), 0);
            }
        };
    }
}
