namespace BlackFlowSpire.Combat;

// Expiry is exclusive. Enemy turns do not consume an incoming player action window.
internal sealed class Blight
{
    private int _until;
    internal static int Window(int round, bool enemyTurn) => round + (enemyTurn ? 1 : 0);
    internal void Add(int window, int layers) => _until = Math.Max(window, _until) + layers;
    internal bool Active(int window) => window < _until;
}
