using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    // Fills every cell: tiles the board with winding paths, then peels them off from the outside in.
    // A path whose head can see the edge past cells already peeled goes next; when none can, a path is cut at a cell
    // that can see the edge, so peeling always finishes. The peel order reversed is a solution, as with Generator.
    public static class KnotGenerator
    {
        static readonly Direction[] AllDirections = { Direction.Up, Direction.Right, Direction.Down, Direction.Left };

        public static LevelData Generate(GeneratorSettings s, ulong seed)
        {
            var rng = new Rng(seed);
            List<List<int>> paths = Tile(s, rng);
            Merge(s, paths);
            List<LineData> peeled = Peel(s, rng, paths);
            peeled.Reverse();
            return new LevelData { width = s.width, height = s.height, lines = peeled.ToArray() };
        }

        static List<List<int>> Tile(GeneratorSettings s, Rng rng)
        {
            int n = s.width * s.height;
            var covered = new bool[n];
            var paths = new List<List<int>>();
            int left = n;
            while (left > 0)
            {
                int start = MostCornered(s, rng, covered);
                var path = new List<int> { start };
                covered[start] = true;
                left--;
                int length = rng.Range(s.minLength, s.maxLength);
                Direction heading = AllDirections[rng.Next(4)];
                while (path.Count < length)
                {
                    int last = path[path.Count - 1];
                    var options = new List<(Direction d, int cell, int degree)>();
                    foreach (Direction d in AllDirections)
                    {
                        int next = Step(s, last, d);
                        if (next < 0 || covered[next]) continue;
                        options.Add((d, next, FreeNeighbours(s, covered, next)));
                    }
                    if (options.Count == 0) break;

                    (Direction d, int cell, int degree) pick = options[0];
                    int straight = options.FindIndex(o => o.d == heading);
                    if (straight >= 0 && rng.NextDouble() >= s.turnChance)
                    {
                        pick = options[straight];
                    }
                    else
                    {
                        // Turn towards the most hemmed-in cell, so the tiling leaves few single holes.
                        int best = int.MaxValue;
                        var ties = new List<int>();
                        for (int i = 0; i < options.Count; i++)
                        {
                            if (options[i].degree < best) { best = options[i].degree; ties.Clear(); }
                            if (options[i].degree == best) ties.Add(i);
                        }
                        pick = options[ties[rng.Next(ties.Count)]];
                    }
                    path.Add(pick.cell);
                    covered[pick.cell] = true;
                    left--;
                    heading = pick.d;
                }
                paths.Add(path);
            }
            return paths;
        }

        static int MostCornered(GeneratorSettings s, Rng rng, bool[] covered)
        {
            int best = int.MaxValue;
            var ties = new List<int>();
            for (int i = 0; i < covered.Length; i++)
            {
                if (covered[i]) continue;
                int degree = FreeNeighbours(s, covered, i);
                if (degree < best) { best = degree; ties.Clear(); }
                if (degree == best) ties.Add(i);
            }
            return ties[rng.Next(ties.Count)];
        }

        // Joins paths shorter than minLength onto a neighbour's end, where the joined path stays within maxLength.
        static void Merge(GeneratorSettings s, List<List<int>> paths)
        {
            bool merged = true;
            while (merged)
            {
                merged = false;
                for (int a = 0; a < paths.Count && !merged; a++)
                {
                    if (paths[a].Count >= s.minLength) continue;
                    for (int b = 0; b < paths.Count && !merged; b++)
                    {
                        if (a == b || paths[a].Count + paths[b].Count > s.maxLength) continue;
                        List<int> joined = Join(s, paths[a], paths[b]);
                        if (joined == null) continue;
                        paths[b] = joined;
                        paths.RemoveAt(a);
                        merged = true;
                    }
                }
            }
        }

        static List<int> Join(GeneratorSettings s, List<int> a, List<int> b)
        {
            for (int flipA = 0; flipA < 2; flipA++)
            {
                for (int flipB = 0; flipB < 2; flipB++)
                {
                    var x = new List<int>(a);
                    var y = new List<int>(b);
                    if (flipA == 1) x.Reverse();
                    if (flipB == 1) y.Reverse();
                    if (!Adjacent(s, x[x.Count - 1], y[0])) continue;
                    x.AddRange(y);
                    return x;
                }
            }
            return null;
        }

        static List<LineData> Peel(GeneratorSettings s, Rng rng, List<List<int>> paths)
        {
            int n = s.width * s.height;
            var occupied = new bool[n];
            foreach (List<int> p in paths) foreach (int c in p) occupied[c] = true;
            var remaining = new List<List<int>>(paths);
            var order = new List<LineData>();

            while (remaining.Count > 0)
            {
                // Whole paths first: any end whose head can see the edge.
                var whole = new List<(int path, bool reversed, Direction d)>();
                for (int p = 0; p < remaining.Count; p++)
                {
                    List<int> path = remaining[p];
                    for (int r = 0; r < (path.Count > 1 ? 2 : 1); r++)
                    {
                        int head = r == 0 ? path[path.Count - 1] : path[0];
                        int prev = path.Count > 1 ? (r == 0 ? path[path.Count - 2] : path[1]) : -1;
                        foreach (Direction d in AllDirections)
                            if (Step(s, head, d) != prev && RayClear(s, occupied, head, d)) whole.Add((p, r == 1, d));
                    }
                }

                if (whole.Count > 0)
                {
                    var pick = whole[rng.Next(whole.Count)];
                    List<int> cells = new List<int>(remaining[pick.path]);
                    if (pick.reversed) cells.Reverse();
                    Take(order, occupied, cells, pick.d);
                    remaining.RemoveAt(pick.path);
                    continue;
                }

                // Otherwise cut a path at a cell that can see the edge; prefer cuts that leave both parts long enough.
                var cuts = new List<(int path, int at, bool towardsTail, Direction d, int rank)>();
                for (int p = 0; p < remaining.Count; p++)
                {
                    List<int> path = remaining[p];
                    for (int i = 0; i < path.Count; i++)
                    {
                        foreach (Direction d in AllDirections)
                        {
                            if (!RayClear(s, occupied, path[i], d)) continue;
                            // Piece tail..i (head at i, previous i-1), or piece end..i (head at i, previous i+1).
                            if (i > 0 && Step(s, path[i], d) != path[i - 1])
                                cuts.Add((p, i, true, d, Rank(s, i + 1, path.Count - i - 1)));
                            if (i < path.Count - 1 && Step(s, path[i], d) != path[i + 1])
                                cuts.Add((p, i, false, d, Rank(s, path.Count - i, i)));
                        }
                    }
                }
                int top = int.MinValue;
                foreach (var c in cuts) top = Math.Max(top, c.rank);
                var best = cuts.FindAll(c => c.rank == top);
                var cut = best[rng.Next(best.Count)];
                List<int> source = remaining[cut.path];
                List<int> piece, rest;
                if (cut.towardsTail)
                {
                    piece = source.GetRange(0, cut.at + 1);
                    rest = source.GetRange(cut.at + 1, source.Count - cut.at - 1);
                }
                else
                {
                    piece = source.GetRange(cut.at, source.Count - cut.at);
                    piece.Reverse();
                    rest = source.GetRange(0, cut.at);
                }
                Take(order, occupied, piece, cut.d);
                if (rest.Count > 0) remaining[cut.path] = rest;
                else remaining.RemoveAt(cut.path);
            }
            return order;
        }

        // Higher is better: both parts at least minLength, then the piece at least minLength, then anything.
        static int Rank(GeneratorSettings s, int piece, int rest)
        {
            if (piece >= s.minLength && (rest == 0 || rest >= s.minLength)) return 2;
            if (piece >= s.minLength) return 1;
            return 0;
        }

        static void Take(List<LineData> order, bool[] occupied, List<int> cells, Direction head)
        {
            foreach (int c in cells) occupied[c] = false;
            order.Add(new LineData { path = cells.ToArray(), head = head });
        }

        static bool RayClear(GeneratorSettings s, bool[] occupied, int from, Direction d)
        {
            int cell = Step(s, from, d);
            while (cell >= 0)
            {
                if (occupied[cell]) return false;
                cell = Step(s, cell, d);
            }
            return true;
        }

        static int FreeNeighbours(GeneratorSettings s, bool[] covered, int cell)
        {
            int count = 0;
            foreach (Direction d in AllDirections)
            {
                int next = Step(s, cell, d);
                if (next >= 0 && !covered[next]) count++;
            }
            return count;
        }

        static bool Adjacent(GeneratorSettings s, int a, int b)
        {
            foreach (Direction d in AllDirections) if (Step(s, a, d) == b) return true;
            return false;
        }

        // The neighbouring cell index, or -1 off the board.
        static int Step(GeneratorSettings s, int cell, Direction d)
        {
            int x = cell % s.width + d.Dx(), y = cell / s.width + d.Dy();
            if (x < 0 || x >= s.width || y < 0 || y >= s.height) return -1;
            return y * s.width + x;
        }
    }
}
