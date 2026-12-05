using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kingdoms
{
    public static class KingdomTerrain
    {
        public const int FogMin = -100, FogSpan = 220;
        // Keep the original outline coordinate limits so existing perimeters still load.
        public static readonly RectInt ExpansionBounds = new(-52, -52, 124, 124);
        const int BasinSideCount = 10;
        const float BasinRadius = 54f;
        static readonly Vector3 BasinCenter = new(WorldGrid.Side * .5f, 0, WorldGrid.Side * .5f);
        static readonly float BasinApothem = BasinRadius * Mathf.Cos(Mathf.PI / BasinSideCount);

        static readonly Plane[] BasinEdges = Enumerable.Range(0, BasinSideCount).Select(side =>
        {
            var outward = Direction(Mathf.PI * .5f + 2 * Mathf.PI * side / BasinSideCount);
            return new Plane(outward, BasinCenter + outward * BasinApothem);
        }).ToArray();

        public readonly struct Mountain
        {
            public readonly Vector3 Center, Shoulder, Summit;
            public readonly float Radius, ShoulderRadius, Angle;

            internal Mountain(Vector3 center, Vector3 shoulder, Vector3 summit, float radius, float shoulderRadius, float angle) =>
                (Center, Shoulder, Summit, Radius, ShoulderRadius, Angle) = (center, shoulder, summit, radius, shoulderRadius, angle);
        }

        public static IEnumerable<Mountain> Mountains()
        {
            const int peakCount = 27;
            float[] passBearings = { -31f, -139f };
            var random = new System.Random(1705);
            var shape = new System.Random(704);
            float Next(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            for (int i = 0; i < peakCount + passBearings.Length; i++)
            {
                bool distant = i >= peakCount;
                float bearing = distant ? passBearings[i - peakCount] * Mathf.Deg2Rad : 2 * Mathf.PI * i / peakCount;
                var radial = Direction(bearing + Next(-.10f, .10f));
                float radius = Next(12, 20);
                float height = radius * 1.1f + Next(4, 13);
                float angle = Next(0, 2 * Mathf.PI);
                // Keep the whole mountain footprint beyond the side it faces, with a varied setback.
                float alignment = BasinEdges.Max(edge => Vector3.Dot(edge.normal, radial));
                float distance = (BasinApothem + radius + Next(1.5f, 5f) + (distant ? 11 : 0)) / alignment;
                var center = BasinCenter + radial * distance - Vector3.up * .08f;
                var offset = new Vector3(Next(-3.5f, 3.5f), 0, Next(-3.5f, 3.5f));
                float shoulderHeight = height * Mathf.Lerp(.59f, .83f, (float)shape.NextDouble());
                float shoulderRadius = radius * Mathf.Lerp(.22f, .39f, (float)shape.NextDouble());
                yield return new Mountain(center, center + offset + Vector3.up * shoulderHeight,
                    center + offset * 1.5f + Vector3.up * height, radius, shoulderRadius, angle);
            }
        }

        static Vector3 Direction(float angle) => new(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        public static bool AllowsExpansion(Vector2Int cell)
        {
            if (!ExpansionBounds.Contains(cell)) return false;
            var center = WorldGrid.Center(cell, Vector2Int.one);
            foreach (var edge in BasinEdges)
            {
                float cellExtent = (Mathf.Abs(edge.normal.x) + Mathf.Abs(edge.normal.z)) * .5f;
                if (edge.GetDistanceToPoint(center) + cellExtent > 0) return false;
            }
            return true;
        }

        internal static Vector3 ClampFocus(Vector3 focus, Vector3 cameraOffset = default, float clearance = 0)
        {
            cameraOffset.y = 0;
            // Start with both ends of the orbit inside the basin, then slide toward the requested focus.
            var centeredFocus = BasinCenter - cameraOffset * .5f;
            var shift = focus - centeredFocus;
            float fraction = 1;
            foreach (var edge in BasinEdges)
            {
                float outward = Vector3.Dot(edge.normal, shift);
                if (outward <= 0) continue;
                float inset = Mathf.Max(0, Vector3.Dot(edge.normal, cameraOffset) + clearance);
                fraction = Mathf.Min(fraction, (-edge.GetDistanceToPoint(centeredFocus) - inset) / outward);
            }
            return centeredFocus + shift * fraction;
        }

        internal static float ClampZoom(Vector3 focus, Vector3 backwards, float distance, float clearance)
        {
            foreach (var edge in BasinEdges)
            {
                float outward = Vector3.Dot(edge.normal, backwards);
                // A direction parallel to the edge has no meaningful travel toward it.
                if (outward > .00001f)
                    distance = Mathf.Min(distance, (-edge.GetDistanceToPoint(focus) - clearance) / outward);
            }
            return distance;
        }
    }
}
