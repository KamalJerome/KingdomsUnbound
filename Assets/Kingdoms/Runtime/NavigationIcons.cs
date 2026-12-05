using System;
using UnityEngine;

namespace Kingdoms
{
    static class NavigationIcons
    {
        static Texture2D world, eye, grid, plate, pennant, move;
        public static Texture2D Plate => plate ? plate : plate = Draw("Icon Backing", point => point.sqrMagnitude < .79f);
        public static Texture2D Move => move ? move : move = Draw("Move Arrow", point =>
            (point.y >= .03f && point.y <= .76f && Mathf.Abs(point.x) < (.76f - point.y) * .83f) ||
            (point.y > -.69f && point.y < .25f && Mathf.Abs(point.x) < .22f));
        public static Texture2D World => world ? world : world = Draw("World", point =>
            Ring(point.magnitude, .75f) || Ring(new Vector2(point.x * 2.15f, point.y).magnitude, .75f) ||
            point.magnitude < .76f && Mathf.Abs(point.y) < .055f);
        public static Texture2D Eye => eye ? eye : eye = Draw("Focus", point =>
            Ring(new Vector2(point.x, point.y * 1.85f).magnitude, .81f) || point.magnitude < .24f);
        public static Texture2D Pennant => pennant ? pennant : pennant = Draw("Pennant", point =>
            (point.x > -.63f && point.x < -.47f && Mathf.Abs(point.y) < .79f) ||
            (point.x >= -.47f && point.x < .73f && Mathf.Abs(point.y - .35f) < .37f - (point.x + .47f) * .25f));
        public static Texture2D Grid => grid ? grid : grid = Draw("Grid", point =>
        {
            if (Mathf.Abs(point.x) > .78f || Mathf.Abs(point.y) > .78f) return false;
            return Mathf.Abs(Mathf.Repeat(point.x + .26f, .52f) - .26f) > .203f ||
                   Mathf.Abs(Mathf.Repeat(point.y + .26f, .52f) - .26f) > .203f ||
                   Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)) > .68f;
        });

        static bool Ring(float distance, float center) => Mathf.Abs(distance - center) < .056f;

        static Texture2D Draw(string name, Func<Vector2, bool> inside)
        {
            const int size = 64;
            var icon = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int coverage = 0;
                for (int sy = 0; sy < 2; sy++)
                for (int sx = 0; sx < 2; sx++)
                    if (inside(new Vector2(x + (sx + .5f) / 2, y + (sy + .5f) / 2) / (size / 2f) - Vector2.one))
                        coverage++;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(coverage * 255 / 4));
            }
            icon.SetPixels32(pixels);
            icon.Apply(false, true);
            return icon;
        }
    }
}
