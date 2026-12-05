using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kingdoms
{
    public readonly struct DefensePiece : IEquatable<DefensePiece>
    {
        public readonly string Id;
        public readonly Vector2Int Anchor;
        public readonly int Turn;

        public DefensePiece(string id, Vector2Int anchor, int turn) => (Id, Anchor, Turn) = (id, anchor, turn);
        public bool Equals(DefensePiece other) => Id == other.Id && Anchor == other.Anchor && Turn == other.Turn;
        public override bool Equals(object obj) => obj is DefensePiece other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Id, Anchor, Turn);
    }

    public sealed class PerimeterPlan
    {
        public static RectInt DrawingBounds => KingdomTerrain.ExpansionBounds;
        public static readonly RectInt StarterBounds = new(-4, -2, 26, 24);
        internal static readonly PerimeterPlan Starter = Rectangle(StarterBounds);
        internal static readonly PerimeterPlan LegacyStarter = Rectangle(new RectInt(2, 2, 16, 16));
        public IReadOnlyList<Vector2Int> Outline { get; }
        public IReadOnlyList<DefensePiece> Pieces { get; }
        public IReadOnlyList<DefensePiece> GateSockets { get; }
        public DefensePiece Gate { get; }
        public RectInt Bounds { get; }
        internal HashSet<Vector2Int> Interior { get; }

        PerimeterPlan(Vector2Int[] outline, IReadOnlyList<DefensePiece> pieces, List<DefensePiece> sockets,
            DefensePiece gate, RectInt bounds, HashSet<Vector2Int> interior)
        {
            Outline = Array.AsReadOnly(outline);
            Pieces = pieces;
            GateSockets = sockets.AsReadOnly();
            Gate = gate;
            Bounds = bounds;
            Interior = interior;
        }

        static PerimeterPlan Rectangle(RectInt bounds)
        {
            var corners = new[] { bounds.min, new Vector2Int(bounds.xMax, bounds.yMin), bounds.max,
                new Vector2Int(bounds.xMin, bounds.yMax) };
            var gate = new DefensePiece("gate", new Vector2Int(bounds.xMin + (bounds.width - 6) / 2, bounds.yMax), 0);
            var problem = Create(corners, gate, out var plan, true);
            if (problem != null) throw new InvalidOperationException(problem);
            return plan;
        }

        readonly struct WallRun
        {
            public readonly Vector2Int Anchor, Step;
            public readonly int Length, GateTurn;
            public WallRun(Vector2Int anchor, Vector2Int step, int length, int gateTurn) =>
                (Anchor, Step, Length, GateTurn) = (anchor, step, length, gateTurn);
            public int Turn => Step.x == 1 ? 0 : 1;
            public DefensePiece GateAt(int offset) => new("gate", Anchor + Step * offset, GateTurn);
        }

        public static bool CanDraw(Vector2Int point) => point.x >= DrawingBounds.xMin && point.x <= DrawingBounds.xMax &&
            point.y >= DrawingBounds.yMin && point.y <= DrawingBounds.yMax;

        public static string Create(IReadOnlyList<Vector2Int> path, DefensePiece preferredGate, out PerimeterPlan plan,
            bool requireGate = false)
        {
            plan = null;
            if (path == null || path.Count < 4 || path.Count > 88) return "Draw at least four corners and close the loop.";
            var outline = path.ToList();
            if (outline.Any(point => !CanDraw(point))) return "Keep the perimeter inside the playable landscape.";
            for (int i = outline.Count - 1; i >= 0; i--)
            {
                var incoming = outline[i] - outline[(i + outline.Count - 1) % outline.Count];
                var outgoing = outline[(i + 1) % outline.Count] - outline[i];
                if (!Straight(incoming) || !Straight(outgoing)) return "Use horizontal and vertical wall runs.";
                if (Cross(incoming, outgoing) != 0) continue;
                if (Dot(incoming, outgoing) <= 0) return "The perimeter cannot double back.";
                outline.RemoveAt(i);
            }
            if (outline.Count < 4) return "Draw a closed perimeter with an interior.";
            int area = 0;
            var visited = new HashSet<Vector2Int>();
            for (int i = 0; i < outline.Count; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Count];
                area += Cross(a, b);
                var step = Unit(b - a);
                for (var point = a; point != b; point += step)
                    if (!visited.Add(point)) return "The perimeter cannot cross or touch itself.";
            }
            if (area == 0) return "Draw a perimeter with an interior.";
            if (area < 0) outline.Reverse();

            var bounds = new RectInt(outline.Min(point => point.x), outline.Min(point => point.y), 0, 0);
            bounds.xMax = outline.Max(point => point.x);
            bounds.yMax = outline.Max(point => point.y);
            var interior = new HashSet<Vector2Int>();
            foreach (var cell in bounds.allPositionsWithin)
            {
                bool inside = false;
                for (int i = 0; i < outline.Count; i++)
                {
                    var a = outline[i];
                    var b = outline[(i + 1) % outline.Count];
                    if (a.x == b.x && a.x > cell.x && cell.y >= Math.Min(a.y, b.y) && cell.y < Math.Max(a.y, b.y))
                        inside = !inside;
                }
                if (inside) interior.Add(cell);
            }

            var problem = RoutePieces(outline, true, preferredGate, requireGate, out var pieces, out var sockets, out var gate);
            if (problem != null) return problem;
            var occupied = new HashSet<Vector2Int>();
            foreach (var piece in pieces)
                foreach (var cell in new RectInt(piece.Anchor, Footprint(piece)).allPositionsWithin)
                    if (interior.Contains(cell) || !occupied.Add(cell))
                        return "The wall runs or towers overlap. Give the bends more room.";
            plan = new PerimeterPlan(outline.ToArray(), pieces.AsReadOnly(), sockets, gate, bounds, interior);
            return null;
        }

        internal static IReadOnlyList<DefensePiece> PreviewPieces(IReadOnlyList<Vector2Int> path,
            Vector2Int? cursor, Vector2Int inside, DefensePiece gate)
        {
            var points = path.ToList();
            if (cursor is Vector2Int end && CanDraw(end) && points.Count > 0 && points[points.Count - 1] != end)
            {
                if (end == points[0] && Create(points, gate, out var closing) == null) return closing.Pieces;
                points.Add(end);
            }
            if (points.Count < 2) return Array.Empty<DefensePiece>();
            for (int i = points.Count - 2; i > 0; i--)
            {
                var direction = points[i] - points[i - 1];
                var next = points[i + 1] - points[i];
                if (Cross(direction, next) == 0 && Dot(direction, next) > 0) points.RemoveAt(i);
            }
            for (int i = 1; i < points.Count; i++)
                if (!Straight(points[i] - points[i - 1])) return Array.Empty<DefensePiece>();
            // Until the loop is closed, put the first run's exterior on the side away from the settlement.
            if (Cross(points[1] - points[0], inside - points[0]) < 0) points.Reverse();
            RoutePieces(points, false, gate, false, out var pieces, out _, out _);
            return pieces;
        }

        static string RoutePieces(List<Vector2Int> outline, bool closed, DefensePiece preferredGate, bool requireGate,
            out List<DefensePiece> pieces, out List<DefensePiece> sockets, out DefensePiece gate)
        {
            pieces = new List<DefensePiece>();
            sockets = new List<DefensePiece>();
            gate = default;
            var dirs = new Vector2Int[closed ? outline.Count : outline.Count - 1];
            var concave = new bool[outline.Count];
            for (int i = 0; i < dirs.Length; i++)
                dirs[i] = Unit(outline[(i + 1) % outline.Count] - outline[i]);
            for (int i = closed ? 0 : 1; i < dirs.Length; i++)
            {
                var previous = dirs[(i + dirs.Length - 1) % dirs.Length];
                if (Cross(previous, dirs[i]) == 0) continue;
                concave[i] = Cross(previous, dirs[i]) < 0;
                var offset = 3 * (Outward(previous) + Outward(dirs[i]));
                var anchor = outline[i] + new Vector2Int(Math.Min(0, offset.x), Math.Min(0, offset.y));
                int turn = offset.y < 0 ? (offset.x < 0 ? 0 : 1) : (offset.x < 0 ? 3 : 2);
                pieces.Add(new DefensePiece("corner_tower", anchor, turn));
            }

            var runs = new List<WallRun>();
            for (int i = 0; i < dirs.Length; i++)
            {
                int next = (i + 1) % outline.Count;
                var direction = dirs[i];
                var a = outline[i] + direction * (concave[i] ? 3 : 0);
                var b = outline[next] - direction * (concave[next] ? 3 : 0);
                int length = Dot(b - a, direction);
                if (length < 0 && closed) return "Leave more space between adjacent tower corners.";
                if (length <= 0) continue;
                var normal = Outward(direction);
                var anchor = new Vector2Int(Math.Min(a.x, b.x) + Math.Min(0, normal.x * 2),
                    Math.Min(a.y, b.y) + Math.Min(0, normal.y * 2));
                int gateTurn = direction.x != 0 ? (direction.x > 0 ? 2 : 0) : (direction.y > 0 ? 3 : 1);
                var run = new WallRun(anchor, direction.x != 0 ? Vector2Int.right : Vector2Int.up, length, gateTurn);
                runs.Add(run);
                for (int offset = 0; offset <= length - 6; offset++) sockets.Add(run.GateAt(offset));
            }
            if (closed && sockets.Count == 0) return "Leave a straight six-tile run for the Gate.";
            if (requireGate && !sockets.Contains(preferredGate)) return "Choose a clear six-tile wall run for the Gate.";
            if (closed)
                gate = sockets.OrderBy(socket => socket.Turn == preferredGate.Turn ? 0 : 1)
                    .ThenBy(socket => (socket.Anchor - preferredGate.Anchor).sqrMagnitude).First();
            else if (sockets.Contains(preferredGate)) gate = preferredGate;
            foreach (var run in runs)
            {
                int gateOffset = Dot(gate.Anchor - run.Anchor, run.Step);
                if (gate.Id != null && gateOffset >= 0 && gateOffset + 6 <= run.Length && run.GateAt(gateOffset).Equals(gate))
                {
                    AddWalls(run, 0, gateOffset, true, pieces);
                    pieces.Add(gate);
                    AddWalls(run, gateOffset + 6, run.Length - gateOffset - 6, false, pieces);
                }
                else AddWalls(run, 0, run.Length, false, pieces);
            }
            return null;
        }

        static void AddWalls(WallRun run, int start, int length, bool halfFirst, List<DefensePiece> pieces)
        {
            int offset = start;
            if (halfFirst && (length & 1) != 0)
            {
                pieces.Add(new DefensePiece("wall_end", run.Anchor + run.Step * offset++, run.Turn));
                length--;
            }
            for (int i = 0; i + 1 < length; i += 2)
                pieces.Add(new DefensePiece("wall_segment", run.Anchor + run.Step * (offset + i), run.Turn));
            if ((length & 1) != 0)
                pieces.Add(new DefensePiece("wall_end", run.Anchor + run.Step * (offset + length - 1), run.Turn));
        }

        public static Vector2Int Footprint(DefensePiece piece)
        {
            var size = piece.Id switch { "gate" => new Vector2Int(6, 2), "wall_end" => new(1, 2),
                "corner_tower" => new(3, 3), _ => new(2, 2) };
            return (piece.Turn & 1) == 0 ? size : new Vector2Int(size.y, size.x);
        }

        static bool Straight(Vector2Int edge) => (edge.x == 0) != (edge.y == 0);
        static Vector2Int Unit(Vector2Int edge) => new(Math.Sign(edge.x), Math.Sign(edge.y));
        static Vector2Int Outward(Vector2Int direction) => new(direction.y, -direction.x);
        static int Cross(Vector2Int a, Vector2Int b) => a.x * b.y - a.y * b.x;
        static int Dot(Vector2Int a, Vector2Int b) => a.x * b.x + a.y * b.y;
    }
}
