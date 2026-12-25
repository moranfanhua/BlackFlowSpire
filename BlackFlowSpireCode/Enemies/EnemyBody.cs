using System.IO.Compression;
using Godot;

namespace BlackFlowSpire.Enemies;

/// <summary>Unity Spine 3.8 draw order and deformed meshes sampled at the source frame rate.</summary>
internal partial class EnemyBody : Node2D
{
    private sealed record Frame(int[] Indices, Vector2[] Points, Vector2[] Uvs, Color[] Colors);
    private sealed record Clip(Frame[] Frames, float Duration, bool Loop, float OffsetY = 0);

    private sealed class Motion
    {
        // Scale the mesh and its anchors together before deriving the idle bounds.
        private const float ModelScale = 1.3f;

        internal readonly Dictionary<string, Clip> Clips = new();
        internal readonly float HitHeight;
        internal readonly float HeadHeight;
        internal readonly Rect2 Bounds;

        internal Motion(string key)
        {
            using var resource = typeof(EnemyBody).Assembly.GetManifestResourceStream($"Enemies.{key}.mesh.gz")
                ?? throw new InvalidDataException(key);
            using var reader = new BinaryReader(new GZipStream(resource, CompressionMode.Decompress));
            int count = reader.ReadUInt16();
            HitHeight = reader.ReadSingle() * ModelScale;
            HeadHeight = reader.ReadSingle() * ModelScale;
            for (int i = 0; i < count; i++)
            {
                string name = reader.ReadString();
                var frames = new Frame[reader.ReadUInt16()];
                Clips.Add(name, new Clip(frames, reader.ReadSingle(), reader.ReadBoolean()));
                for (int j = 0; j < frames.Length; j++)
                {
                    int vertices = reader.ReadUInt16();
                    var indices = new int[reader.ReadUInt16()];
                    var points = new Vector2[vertices];
                    var uvs = new Vector2[vertices];
                    var colors = new Color[vertices];
                    for (int k = 0; k < vertices; k++)
                    {
                        points[k] = new Vector2(reader.ReadSingle(), reader.ReadSingle()) * ModelScale;
                        uvs[k] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                        colors[k] = Color.Color8(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                        if (name == "Idle") Bounds = Bounds.Expand(points[k]);
                    }
                    for (int k = 0; k < indices.Length; k++) indices[k] = reader.ReadUInt16();
                    frames[j] = new Frame(indices, points, uvs, colors);
                }
            }

            // The pilot has only a grounded shot. Reuse its frames at the flying idle height.
            if (key == "enemy_1347_fyshp_2")
                Clips["Attack"] = Clips["B_Attack"] with { OffsetY = -Definitions.StreetPilot.FlightHeight };
        }
    }

    private static readonly Dictionary<string, Motion> Motions = new();
    private Motion _motion = null!;
    private Texture2D _atlas = null!;
    private Clip _clip = null!;
    private string _formPrefix = "";
    private bool _dying;
    private int _frame;
    private double _elapsed;
    internal float LoopSpeed { get; set; } = 1;
    private const double DamageFlashDuration = 0.3;
    private double _flashRemaining;

    internal Rect2 BodyBounds => _motion.Bounds;
    internal float HitHeight => _motion.HitHeight;
    internal float HeadHeight => _motion.HeadHeight;
    internal static string AtlasPath(string key) => $"res://BlackFlowSpire/Animations/Enemies/{key}.png";

    internal void Initialize(string key)
    {
        if (!Motions.TryGetValue(key, out var motion)) Motions[key] = motion = new Motion(key);
        _motion = motion;
        _atlas = ResourceLoader.Load<Texture2D>(AtlasPath(key));
        TextureFilter = TextureFilterEnum.Linear;
        Play(motion.Clips.ContainsKey("Born") ? "Born" : "Idle");
    }

    // A form supplies its own Idle/Attack/Die clips. Unchanged actions fall back to the base set.
    internal void SetForm(string prefix, string? transition = null)
    {
        if (_dying) return;
        if (!_motion.Clips.ContainsKey(prefix + "Idle"))
            throw new ArgumentException($"Missing idle animation for form '{prefix}'.", nameof(prefix));
        _formPrefix = prefix;
        Play(transition ?? "Idle");
    }

    internal void Play(string trigger)
    {
        if (_dying) return;
        if (trigger == "Hit")
        {
            _flashRemaining = DamageFlashDuration;
            return;
        }
        if (!_motion.Clips.TryGetValue(_formPrefix + trigger, out var clip) &&
            !_motion.Clips.TryGetValue(trigger, out clip)) return;
        if (trigger == "Die" || trigger.StartsWith("Die_", StringComparison.Ordinal))
        {
            _dying = true;
            Show();
        }
        _clip = clip;
        _frame = 0;
        _elapsed = 0;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        // SpineAnimator.OnTakeDamage interpolates to red and back without interrupting the pose.
        if (_flashRemaining > 0)
        {
            _flashRemaining = Math.Max(0, _flashRemaining - delta);
            float weight = 1 - Math.Abs((float)(2 * _flashRemaining / DamageFlashDuration - 1));
            SelfModulate = Colors.White.Lerp(Colors.Red, weight);
        }
        _elapsed += _clip.Loop ? delta * LoopSpeed : delta;
        if (_elapsed >= _clip.Duration)
        {
            if (_clip.Loop) _elapsed %= _clip.Duration;
            else if (!_dying) Play("Idle");
        }
        int next = (int)(Math.Min(1, _elapsed / _clip.Duration) * _clip.Frames.Length);
        next = Math.Min(next, _clip.Frames.Length - 1);
        if (_frame == next) return;
        _frame = next;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var frame = _clip.Frames[_frame];
        if (frame.Indices.Length == 0) return;
        if (_clip.OffsetY != 0) DrawSetTransform(Vector2.Down * _clip.OffsetY);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), frame.Indices, frame.Points,
            frame.Colors, frame.Uvs, texture: _atlas.GetRid());
    }
}
