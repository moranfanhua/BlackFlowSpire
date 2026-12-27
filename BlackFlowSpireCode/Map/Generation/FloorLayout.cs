using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Map.Generation;

// Grid observations from MaaAssistantArknights resource/roguelike/BlackFlow/map_templates.json
// (2dfb06b609). Each character records roads to the right (>), down (v), both (+) or neither (.).
// Coordinates are (row, column) from the top left. Only road endpoints are playable.
internal sealed class FloorLayout
{
    public string Id { get; }
    public int Width { get; }
    public int Height { get; }
    public int Start { get; }
    public int[] Exits { get; }
    public IReadOnlyDictionary<int, int[]> Roads { get; }
    public int ShortestExitDistance { get; }

    private FloorLayout(string id, (int Row, int Col) start, (int Row, int Col)[] exits, params string[] rows)
    {
        Id = id;
        Width = rows[0].Length;
        Height = rows.Length;
        int NodeId((int Row, int Col) p) => (Height - 1 - p.Row) * Width + p.Col;
        Start = NodeId(start);
        Exits = exits.Select(NodeId).ToArray();
        var roads = new SortedDictionary<int, List<int>>();
        void Connect(int a, int b)
        {
            if (!roads.ContainsKey(a)) roads[a] = [];
            if (!roads.ContainsKey(b)) roads[b] = [];
            roads[a].Add(b);
            roads[b].Add(a);
        }
        for (var row = 0; row < Height; row++)
        for (var col = 0; col < Width; col++)
        {
            var node = NodeId((row, col));
            var symbol = rows[row][col];
            if (symbol is '>' or '+') Connect(node, node + 1);
            if (symbol is 'v' or '+') Connect(node, node - Width);
        }
        Roads = roads.ToDictionary(pair => pair.Key, pair => pair.Value.Order().ToArray());
        var distance = new Dictionary<int, int> { [Start] = 0 };
        var queue = new Queue<int>();
        queue.Enqueue(Start);
        while (queue.TryDequeue(out var node))
            foreach (var next in Roads[node])
                if (distance.TryAdd(next, distance[node] + 1)) queue.Enqueue(next);
        ShortestExitDistance = Exits.Min(exit => distance[exit]);
    }

    public static IReadOnlyList<FloorLayout> ForFloor(int actIndex) => Floors[actIndex];

    private static readonly FloorLayout[][] Floors =
    [
        [
            new("floor-1-horizontal-fork", (1, 0), [(0, 4), (2, 4)], ".>++.", ">>+v.", ".>>>."),
            new("floor-1-single-exit", (1, 1), [(1, 4)], ".+>v.", ">+.+.", ".>>.."),
            new("floor-1-vertical-fork", (1, 2), [(2, 0), (0, 4)], ".+v+.", ">vv+.", ">.>.."),
        ],
        [
            new("floor-2-01", (3, 0), [(0, 2), (2, 4)], "+>>v.", "v.>v.", "+>>+v", ">>>>."),
            new("floor-2-02", (3, 1), [(0, 1), (3, 4)], "+.v+.", ">++>.", "+v++v", ">>..."),
            new("floor-2-03", (2, 1), [(0, 2), (2, 4)], "v+.+v", "++>>v", ">++.v", ">>>>."),
            new("floor-2-04", (3, 2), [(3, 0), (1, 4)], "+++>v", "vv>+.", "v++>v", "....."),
            new("floor-2-05", (2, 2), [(2, 0), (0, 4)], ".+>>.", "++>>v", "v++>v", ">.>>."),
            new("floor-2-06", (0, 2), [(2, 0), (3, 2)], "++>+.", "v>v>v", "..++v", ".>>.."),
            new("floor-2-07", (3, 4), [(1, 1), (0, 3)], "+>vv.", ">>vvv", "+>+>v", ".>>>."),
            new("floor-2-08", (1, 4), [(1, 0), (3, 1)], ">+++v", "+.+>v", "..v>v", ".>..."),
            new("floor-2-09", (0, 4), [(3, 0), (3, 4)], ".>>+.", "++++.", "v>+>v", ".>.>."),
            new("floor-2-10", (0, 4), [(3, 2), (2, 4)], ">>++.", ">++>v", ".+v..", "..>.."),
        ],
        [
            new("floor-3-01", (2, 0), [(2, 5)], "..+v.v.", ".+v+>+v", ">v+>+>v", ".>+.>.v", "..>>>>."),
            new("floor-3-02", (2, 0), [(2, 6)], ">>>+++v", ">++>>>v", ">v...+v", "v>>>+..", ">>>>..."),
            new("floor-3-03", (3, 1), [(1, 4)], ".>++>>.", "v.+++v.", ">>>vv+v", "+>+vv>v", "...>.>."),
            new("floor-3-04", (1, 1), [(2, 5)], "..+.v..", "+>++>>v", ">++v.>.", ".vv+>+v", ">>>.>.."),
            new("floor-3-05", (4, 3), [(0, 3)], "+>>++>v", ".>>>>vv", "..>+>v.", ">++v.+v", ".>.>>>."),
            new("floor-3-06", (4, 4), [(2, 2)], "..>+v..", "...+>v.", "+>>v.+v", "++>.>.v", ">>>>.>."),
            new("floor-3-07", (1, 4), [(4, 0)], ".>>++.v", "+>>++.v", ".+>+>>v", "+>+..>.", ">>....."),
            new("floor-3-08", (0, 4), [(3, 4)], ".+++>+.", ">v+..v.", ">++.+>v", "+.>+v.v", ">>..>.."),
            new("floor-3-09", (4, 5), [(1, 2)], "v+>>.+v", "+>+>++v", ">+>>.vv", "....+v.", "..>>>.."),
            new("floor-3-10", (2, 6), [(3, 3)], "+>>++.v", "v.v+>+.", "+>+v.+.", "+>..vv.", ">>>>>>."),
        ],
        [
            new("floor-4-01", (4, 0), [(0, 3), (4, 6), (1, 7)], "..>v+>.v", "vv.>v.+.", "vvv.>+>v", "++>>+++v", ">>.>>>>."),
            new("floor-4-03", (4, 1), [(0, 0), (0, 4), (3, 5)], "+>>v>v+v", ">+>+>>+v", ".v++>v+v", ">.+..>vv", ".>..>>.."),
            new("floor-4-04", (4, 3), [(3, 0), (2, 6), (1, 7)], ".+v+>>>v", ".+>++v..", "+..+>>..", "v>>+>>+.", ".>>>>>.."),
            new("floor-4-05", (3, 3), [(0, 2), (0, 7), (3, 7)], "++>+>>vv", "+>.>v.>v", ">.++>>+.", "..+>+>>.", "..>....."),
            new("floor-4-06", (3, 4), [(1, 1), (0, 4), (1, 7)], "....vv..", ".vv>>+vv", ">+>+>+>v", "...+>.+v", "..>.>>.."),
            new("floor-4-07", (2, 4), [(0, 0), (3, 3), (2, 7)], "v+.v>vv.", ">v.>>>vv", ">vv.>>vv", ".++vv.vv", "..>>>>>."),
            new("floor-4-08", (1, 4), [(0, 0), (3, 1), (0, 7)], ">>+>++vv", ">>>++>>v", "..>>+.+v", ".>>+v.v.", "..>....."),
            new("floor-4-09", (1, 5), [(3, 1), (0, 4), (4, 7)], "v.>v>>>v", ">+.v+>vv", "v+v+v.+.", ">+v>v+..", ".>>>>>>."),
            new("floor-4-10", (0, 5), [(4, 0), (4, 6), (1, 7)], "v...+.+v", "+>+v+.+.", "+>>+>>>.", "v..++>>v", "..>>>>.."),
            new("floor-4-11", (1, 6), [(0, 1), (3, 2), (4, 5)], "+>>v.v+v", "+++>++v.", "..v..v>.", ".>.>+>v.", "...>>>.."),
        ],
        [
            new("floor-5-01", (1, 0), [(2, 5)], "..>>++>vv.", ">+>+...++.", "...+>>>++v", ".++>>+>.v.", "...>>....."),
            new("floor-5-02", (0, 2), [(4, 5)], "..>++>+v.v", ">v.vv.v+>v", ".++.v>.v.v", ">+>>.+++..", ">>..>>.>>."),
            new("floor-5-03", (0, 2), [(3, 8)], "+>+>>>>>vv", "v.v>v..>>v", "v.>>>++>+v", "+v.v.+..>v", ">..>>.>>>."),
            new("floor-5-04", (0, 2), [(1, 8)], "..+>++>vvv", "..v.>+>vvv", "..>v.++>>v", ".v.++v.>>v", ">>>...>>>."),
            new("floor-5-05", (2, 3), [(4, 7)], ".....+vv..", "...+>.v++.", ".>+>++>++v", "v.v.+.+>.v", ">>>>>>.>>."),
            new("floor-5-06", (1, 4), [(3, 7)], "+>>>+++>>v", "v.+>vv>.+v", "+>v.+v.>.v", ">v>.v>+v>.", ".>>>...>.."),
            new("floor-5-07", (4, 5), [(1, 5)], "v>v.vv++>v", "+>>+v>vv.v", "..+vv.>v+.", ".+++>+++v.", ".>.>>>>.>."),
            new("floor-5-08", (1, 6), [(4, 2)], ">>>+++>+.", ">+>vv>.v.", ">++v+>v>v", ".vvv>.+>v", "......>>."),
            new("floor-5-09", (4, 7), [(2, 4)], ".+>>v.+>+.", ".+>>>vv...", "+>vv>vvv.v", "v.>v.++>+.", ">>>>>..>.."),
            new("floor-5-10", (4, 9), [(3, 2)], "..+>+.....", ">vvvvv.>v.", ".+.+>>v.>v", "+>>>.+>+>v", ">>>>>>>>>."),
        ],
    ];
}
