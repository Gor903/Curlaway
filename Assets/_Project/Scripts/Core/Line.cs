using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    // A path of orthogonally adjacent cells ordered tail to head; the head points in HeadDirection.
    public sealed class Line
    {
        readonly GridPos[] cells;
        readonly IReadOnlyList<GridPos> readOnlyCells;

        public int Id { get; }
        public Direction HeadDirection { get; }
        public IReadOnlyList<GridPos> Cells => readOnlyCells;
        public GridPos Head => cells[cells.Length - 1];
        public int Length => cells.Length;

        public Line(int id, IReadOnlyList<GridPos> path, Direction headDirection)
        {
            if (path == null || path.Count == 0)
                throw new ArgumentException("A line needs at least one cell.", nameof(path));
            if (!Enum.IsDefined(typeof(Direction), headDirection))
                throw new ArgumentException("Line " + id + " has no valid head direction (" + (int)headDirection + ").", nameof(headDirection));

            cells = new GridPos[path.Count];
            var seen = new HashSet<GridPos>();
            for (int i = 0; i < path.Count; i++)
            {
                if (!seen.Add(path[i]))
                    throw new ArgumentException("Line " + id + " visits " + path[i] + " twice.", nameof(path));
                if (i > 0 && path[i - 1].DirectionTo(path[i]) == null)
                    throw new ArgumentException("Line " + id + " jumps from " + path[i - 1] + " to " + path[i] + ".", nameof(path));
                cells[i] = path[i];
            }

            // An arrow pointing back into its own neck can never leave; that is a malformed line, not a hard one.
            if (cells.Length > 1 && cells[cells.Length - 2] == cells[cells.Length - 1].Step(headDirection))
                throw new ArgumentException("Line " + id + " points back into itself.", nameof(headDirection));

            readOnlyCells = Array.AsReadOnly(cells);
            Id = id;
            HeadDirection = headDirection;
        }

        // Each change of direction along the path, including the turn into the arrowhead, since the eye has to follow that too.
        public int Corners
        {
            get
            {
                int corners = 0;
                Direction? previous = null;
                for (int i = 1; i <= cells.Length; i++)
                {
                    Direction current = i < cells.Length ? cells[i - 1].DirectionTo(cells[i]).Value : HeadDirection;
                    if (previous.HasValue && previous.Value != current) corners++;
                    previous = current;
                }
                return corners;
            }
        }
    }
}
