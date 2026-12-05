using System.Collections.Generic;
using UnityEngine;

namespace Kingdoms
{
    internal enum MoatModule { Straight, CornerOuter, CornerInner, BridgeCrossing }

    internal sealed class MoatPlan
    {
        internal const string Id = "moat";
        const int Width = 3, WallClearance = 3, BridgeLength = 6;

        internal readonly struct Section
        {
            public readonly MoatModule Module;
            public readonly RectInt Footprint;
            public readonly int Turn, Length;
            public Section(MoatModule module, RectInt footprint, int turn, int length) =>
                (Module, Footprint, Turn, Length) = (module, footprint, turn, length);
            public Vector3 Center => WorldGrid.Center(Footprint.position, Footprint.size);
        }

        public readonly List<Section> Sections = new();
        public readonly HashSet<Vector2Int> Cells = new();
        public Section Bridge { get; private set; }

        internal static string TryCreate(PerimeterPlan perimeter, out MoatPlan layout)
        {
            layout = null;
            var moat = new MoatPlan();
            var outline = perimeter.Outline;
            int count = outline.Count;
            var dirs = new Vector2Int[count];
            var corners = new Vector2[count];
            var walls = new HashSet<Vector2Int>();
            foreach (var piece in perimeter.Pieces)
                foreach (var cell in new RectInt(piece.Anchor, PerimeterPlan.Footprint(piece)).allPositionsWithin)
                    walls.Add(cell);

            for (int i = 0; i < count; i++)
            {
                var delta = outline[(i + 1) % count] - outline[i];
                dirs[i] = new Vector2Int(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
            }

            for (int i = 0; i < count; i++)
            {
                var incoming = dirs[(i + count - 1) % count];
                var outgoing = dirs[i];
                var ports = outgoing - incoming;
                int turn = ports.x > 0 ? (ports.y > 0 ? 0 : 3) : (ports.y > 0 ? 1 : 2);
                bool outer = incoming.x * outgoing.y - incoming.y * outgoing.x > 0;
                corners[i] = outline[i] + (Vector2)(Outward(incoming) + Outward(outgoing)) * (WallClearance + Width * .5f);
                var problem = Add(outer ? MoatModule.CornerOuter : MoatModule.CornerInner, corners[i], turn, Width);
                if (problem != null) return problem;
            }

            var gate = perimeter.Gate;
            var bridgeCenter = BridgeCenter(gate);
            bool hasBridge = false;
            for (int i = 0; i < count; i++)
            {
                var direction = dirs[i];
                var start = corners[i] + (Vector2)direction * (Width * .5f);
                var end = corners[(i + 1) % count] - (Vector2)direction * (Width * .5f);
                int length = Mathf.RoundToInt(Vector2.Dot(end - start, direction));
                if (length < 0) return "Leave more room between wall turns for the Moat.";
                int turn = direction.x != 0 ? (direction.x > 0 ? 2 : 0) : (direction.y > 0 ? 3 : 1);
                int bridgeStart = -1;
                if (gate.Turn == turn && Mathf.Abs(Vector2.Dot(bridgeCenter - start, Outward(direction))) < .01f)
                {
                    int offset = Mathf.RoundToInt(Vector2.Dot(bridgeCenter - start, direction)) - BridgeLength / 2;
                    if (offset >= 0 && offset + BridgeLength <= length) bridgeStart = offset;
                }
                for (int offset = 0; offset < length;)
                {
                    bool bridge = offset == bridgeStart;
                    int endOffset = bridgeStart > offset ? bridgeStart : length;
                    int span = bridge ? BridgeLength : Mathf.Min(2, endOffset - offset);
                    var center = start + (Vector2)direction * (offset + span * .5f);
                    var problem = Add(bridge ? MoatModule.BridgeCrossing : MoatModule.Straight, center, turn, span);
                    if (problem != null) return problem;
                    hasBridge |= bridge;
                    offset += span;
                }
            }

            if (!hasBridge) return "Leave a straight six-tile Moat crossing in front of the Gate.";
            layout = moat;
            return null;

            string Add(MoatModule module, Vector2 center, int turn, int length)
            {
                var size = (turn & 1) == 0 ? new Vector2Int(length, Width) : new Vector2Int(Width, length);
                var footprint = new RectInt(Vector2Int.RoundToInt(center - (Vector2)size * .5f), size);
                foreach (var cell in footprint.allPositionsWithin)
                {
                    if (perimeter.Interior.Contains(cell) || walls.Contains(cell) || !moat.Cells.Add(cell))
                        return "Leave a wider gap between walls for the Moat.";
                    if (!KingdomTerrain.AllowsExpansion(cell))
                        return "Leave three tiles of open ground outside the fortifications for the Moat.";
                }
                var section = new Section(module, footprint, turn, length);
                moat.Sections.Add(section);
                if (module == MoatModule.BridgeCrossing) moat.Bridge = section;
                return null;
            }
        }

        static Vector2 BridgeCenter(DefensePiece gate)
        {
            var outward = gate.Turn switch
            {
                0 => Vector2Int.up, 1 => Vector2Int.left, 2 => Vector2Int.down, _ => Vector2Int.right
            };
            return gate.Anchor + (Vector2)PerimeterPlan.Footprint(gate) * .5f +
                (Vector2)outward * (WallClearance + Width * .5f - 1);
        }

        static Vector2Int Outward(Vector2Int direction) => new(direction.y, -direction.x);
    }
}
