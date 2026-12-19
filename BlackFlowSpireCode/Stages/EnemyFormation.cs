namespace BlackFlowSpire.Stages;

// Local coordinates of the native enemy container. The origin of a mesh is its
// ground contact, which need not be centered between its left and right edges.
internal static class EnemyFormation
{
    internal readonly record struct Bounds(float Left, float Width);
    internal readonly record struct Placement(float X, float Y, float Scale);

    internal static Placement[] Arrange(IReadOnlyList<Bounds> enemies, float cameraScale)
    {
        if (enemies.Count == 0) return [];

        const float ground = 200f;
        const float preferredGap = 70f;
        // NHealthBar extends 12 units past each side of the hitbox.
        const float minimumGap = 32f;
        float halfScreen = 960f / cameraScale;
        float available = halfScreen - 72f;
        int gaps = enemies.Count - 1;
        float total = enemies.Sum(e => e.Width);
        float gap = gaps == 0 ? 0 : Math.Clamp((available - total) / gaps, minimumGap, preferredGap);
        // Leave space for the models even after arbitrarily many repeat summons.
        gap = Math.Min(gap, available / (2 * enemies.Count));
        float scale = Math.Min(1f, (available - gaps * gap) / total);
        float cursor = (halfScreen - total * scale - gaps * gap) * 0.5f;
        float depth = enemies.Count >= 4 && gap < preferredGap ? 20f : 0f;
        var result = new Placement[enemies.Count];
        for (int i = 0; i < enemies.Count; i++)
        {
            var bounds = enemies[i];
            float x = cursor - bounds.Left * scale;
            float y = ground + (i % 2 == 0 ? depth : -depth);
            result[i] = new Placement(x, y, scale);
            cursor += bounds.Width * scale + gap;
        }
        return result;
    }
}
