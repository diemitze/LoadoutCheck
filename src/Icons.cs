using System.Collections.Generic;
using UnityEngine;

namespace LoadoutCheck
{
    // Badges are drawn in code (distance fields) so the mod ships no image files.
    // Shape and colour both differ, so they stay readable for colour-blind players.
    internal static class Icons
    {
        private const int Size = 64;
        private static readonly Dictionary<Tag, Sprite> Cache = new Dictionary<Tag, Sprite>();

        public static Sprite Get(Tag tag)
        {
            if (Cache.TryGetValue(tag, out var s) && s != null) return s;
            var tex = Build(tag);
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            Cache[tag] = s;
            return s;
        }

        public static void Clear()
        {
            foreach (var s in Cache.Values)
            {
                if (s == null) continue;
                Object.Destroy(s.texture);
                Object.Destroy(s);
            }
            Cache.Clear();
        }

        private static Texture2D Build(Tag tag)
        {
            Color bg, fg;
            switch (tag)
            {
                case Tag.HeavyBleed: bg = new Color(0.62f, 0.04f, 0.06f); fg = Color.white; break;
                case Tag.LightBleed: bg = new Color(0.88f, 0.25f, 0.30f); fg = Color.white; break;
                case Tag.Fracture: bg = new Color(0.92f, 0.52f, 0.08f); fg = Color.white; break;
                case Tag.Pain: bg = new Color(0.45f, 0.30f, 0.80f); fg = Color.white; break;
                case Tag.Heal: bg = new Color(0.16f, 0.62f, 0.28f); fg = Color.white; break;
                case Tag.Stim: bg = new Color(0.08f, 0.60f, 0.66f); fg = Color.white; break;
                case Tag.Surgery: bg = new Color(0.15f, 0.30f, 0.62f); fg = Color.white; break;
                case Tag.BigHeal: bg = new Color(0.05f, 0.60f, 0.45f); fg = Color.white; break;
                case Tag.Regen: bg = new Color(0.05f, 0.60f, 0.45f); fg = Color.white; break;
                case Tag.Stamina: bg = new Color(0.50f, 0.68f, 0.10f); fg = Color.white; break;
                case Tag.Carry: bg = new Color(0.38f, 0.44f, 0.56f); fg = Color.white; break;
                case Tag.Radiation: bg = new Color(0.90f, 0.76f, 0.08f); fg = new Color(0.08f, 0.08f, 0.08f); break;
                case Tag.Focus: bg = new Color(0.78f, 0.25f, 0.58f); fg = Color.white; break;
                case Tag.Water: bg = new Color(0.14f, 0.50f, 0.85f); fg = Color.white; break;
                default: bg = new Color(0.55f, 0.36f, 0.20f); fg = Color.white; break;
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    // -1..1, y up
                    float u = (x + 0.5f) / Size * 2f - 1f;
                    float v = (y + 0.5f) / Size * 2f - 1f;

                    float disc = Mathf.Sqrt(u * u + v * v) - 0.96f;
                    float ring = Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.90f) - 0.07f;
                    float glyph = Glyph(tag, u, v);

                    Color c = Color.clear;
                    c = Over(c, bg, Cover(disc));
                    c = Over(c, new Color(0f, 0f, 0f, 0.85f), Cover(ring));
                    c = Over(c, fg, Cover(glyph));
                    px[y * Size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static float Cover(float d) => Mathf.Clamp01(0.5f - d * Size * 0.5f);

        private static Color Over(Color under, Color over, float cover)
        {
            float a = over.a * cover;
            float outA = a + under.a * (1f - a);
            if (outA <= 0f) return Color.clear;
            var rgb = (new Vector3(over.r, over.g, over.b) * a
                     + new Vector3(under.r, under.g, under.b) * under.a * (1f - a)) / outA;
            return new Color(rgb.x, rgb.y, rgb.z, outA);
        }

        // Signed distance of the white glyph, negative inside.
        private static float Glyph(Tag tag, float u, float v)
        {
            switch (tag)
            {
                case Tag.HeavyBleed:
                    // two drops, the big one in front
                    return Mathf.Min(Drop(u + 0.30f, v - 0.12f, 0.34f), Drop(u - 0.22f, v + 0.06f, 0.46f));
                case Tag.LightBleed:
                    // hollow drop, so it reads as the lighter sibling of the two filled drops
                    return Mathf.Max(Drop(u, v, 0.62f), -Drop(u / 0.55f, (v - 0.03f) / 0.55f + 0.03f, 0.62f) * 0.55f);
                case Tag.Stim:
                    return Syringe(u, v);
                case Tag.Surgery:
                    return Mathf.Abs(Plus(u, v) + 0.06f) - 0.06f;
                case Tag.BigHeal:
                    return Heart(u, v);
                case Tag.Regen:
                    return Mathf.Max(Heart(u, v), -Heart(u / 0.55f, v / 0.55f) * 0.55f);
                case Tag.Stamina:
                    return Bolt(u, v);
                case Tag.Carry:
                    return Dumbbell(u, v);
                case Tag.Radiation:
                    return Trefoil(u, v);
                case Tag.Focus:
                    return Eye(u, v);
                case Tag.Fracture:
                    return Bone(u, v);
                case Tag.Pain:
                    return Pill(u, v);
                case Tag.Heal:
                    return Plus(u, v);
                case Tag.Water:
                    return Drop(u, v, 0.55f);
                default:
                    return Food(u, v);
            }
        }

        private static float Box(float u, float v, float hx, float hy)
        {
            float dx = Mathf.Abs(u) - hx, dy = Mathf.Abs(v) - hy;
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                 + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        private static float Circle(float u, float v, float cx, float cy, float r)
            => Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - r;

        // Distance to a segment, minus radius: a capsule.
        private static float Capsule(float u, float v, float ax, float ay, float bx, float by, float r)
        {
            float pax = u - ax, pay = v - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        // Teardrop: a circle with a cone to a point above it. Height ~ 2.6 * r.
        private static float Drop(float u, float v, float r)
        {
            float cy = -r * 0.45f;
            float apex = cy + r * 2.0f;
            float circle = Circle(u, v, 0f, cy, r);

            // cone: half-planes tangent to the circle, meeting at the apex
            float d = apex - cy;
            float sin = r / d;
            float cos = Mathf.Sqrt(1f - sin * sin);
            float nx = cos, ny = sin;
            float du = Mathf.Abs(u) * nx + (v - apex) * ny;
            float cone = Mathf.Max(du, (cy + r * sin) - v);
            return Mathf.Min(circle, cone);
        }

        private static float Bone(float u, float v)
        {
            // slanted bone: shaft plus two knobs at each end
            const float ax = -0.42f, ay = -0.42f, bx = 0.42f, by = 0.42f;
            float shaft = Capsule(u, v, ax, ay, bx, by, 0.12f);
            float k = 0.13f, o = 0.12f;
            float knobs = Mathf.Min(
                Mathf.Min(Circle(u, v, ax - o, ay + o, k), Circle(u, v, ax + o, ay - o, k)),
                Mathf.Min(Circle(u, v, bx - o, by + o, k), Circle(u, v, bx + o, by - o, k)));
            return Mathf.Min(shaft, knobs);
        }

        private static float Plus(float u, float v)
            => Mathf.Min(Box(u, v, 0.14f, 0.5f), Box(u, v, 0.5f, 0.14f));

        private static float Heart(float u, float v)
        {
            const float a = 0.28f, c = -0.04f;
            float k = a * 0.7071f;
            // square turned 45 degrees plus a circle on each upper side
            float ru = (Mathf.Abs(u) + (v - c)) * 0.7071f, rv = (-Mathf.Abs(u) + (v - c)) * 0.7071f;
            float diamond = Mathf.Max(Mathf.Abs(ru) - a, Mathf.Abs(rv) - a);
            float lobes = Circle(Mathf.Abs(u), v, k, c + k, a);
            return Mathf.Min(diamond, lobes);
        }

        private static readonly float[] BoltPoints = { 0.15f, 0.65f, -0.28f, -0.05f, 0.0f, -0.05f, -0.15f, -0.65f, 0.30f, 0.08f, 0.02f, 0.08f };

        private static float Trefoil(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            float a = Mathf.Atan2(v, u);
            float blades = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                float diff = Mathf.Abs(Mathf.Repeat(a - (Mathf.PI / 2f + i * 2f * Mathf.PI / 3f) + Mathf.PI, 2f * Mathf.PI) - Mathf.PI);
                float d = Mathf.Max(Mathf.Max(r - 0.74f, 0.30f - r), (diff - Mathf.PI / 6f) * Mathf.Max(r, 0.3f));
                blades = Mathf.Min(blades, d);
            }
            return Mathf.Min(blades, r - 0.12f);
        }

        private static float Bolt(float u, float v)
            => Poly(u, v, BoltPoints);

        private static float Dumbbell(float u, float v)
        {
            float bar = Box(u, v, 0.55f, 0.06f);
            float inner = Mathf.Min(Box(u - 0.34f, v, 0.08f, 0.30f), Box(u + 0.34f, v, 0.08f, 0.30f));
            float outer = Mathf.Min(Box(u - 0.50f, v, 0.06f, 0.20f), Box(u + 0.50f, v, 0.06f, 0.20f));
            return Mathf.Min(bar, Mathf.Min(inner, outer));
        }

        private static float Eye(float u, float v)
        {
            // almond: two big circles overlapped, with the pupil cut out
            float lens = Mathf.Max(Circle(u, v, 0f, -0.5f, 0.72f), Circle(u, v, 0f, 0.5f, 0.72f));
            return Mathf.Max(lens, -Circle(u, v, 0f, 0f, 0.17f));
        }

        // Signed distance to a polygon given as x,y pairs, negative inside.
        private static float Poly(float u, float v, float[] pts)
        {
            int n = pts.Length / 2;
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ax = pts[i * 2], ay = pts[i * 2 + 1], bx = pts[j * 2], by = pts[j * 2 + 1];
                float ex = bx - ax, ey = by - ay, wx = u - ax, wy = v - ay;
                float t = Mathf.Clamp01((wx * ex + wy * ey) / (ex * ex + ey * ey));
                float dx = wx - ex * t, dy = wy - ey * t;
                d = Mathf.Min(d, dx * dx + dy * dy);
                if ((ay > v) != (by > v) && u < (bx - ax) * (v - ay) / (by - ay) + ax) inside = !inside;
            }
            d = Mathf.Sqrt(d);
            return inside ? -d : d;
        }

        private static float Syringe(float u, float v)
        {
            // tilted: barrel, flange, plunger rod and cap, needle
            float c = Mathf.Cos(0.785f), sn = Mathf.Sin(0.785f);
            float ru = u * c + v * sn, rv = -u * sn + v * c;
            float barrel = Box(ru, rv, 0.34f, 0.15f);
            float flange = Box(ru + 0.34f, rv, 0.05f, 0.27f);
            float rod = Box(ru + 0.52f, rv, 0.18f, 0.05f);
            float cap = Box(ru + 0.72f, rv, 0.04f, 0.17f);
            float needle = Box(ru - 0.60f, rv, 0.26f, 0.035f);
            float tip = Box(ru - 0.36f, rv, 0.04f, 0.09f);
            return Mathf.Min(Mathf.Min(barrel, flange), Mathf.Min(Mathf.Min(rod, cap), Mathf.Min(needle, tip)));
        }

        private static float Pill(float u, float v)
        {
            // tilted capsule with a gap line across the middle
            float c = Mathf.Cos(0.7f), s = Mathf.Sin(0.7f);
            float ru = u * c + v * s, rv = -u * s + v * c;
            float body = Capsule(ru, rv, -0.26f, 0f, 0.26f, 0f, 0.26f);
            float gap = Box(ru, rv, 0.035f, 0.5f);
            return Mathf.Max(body, -gap);
        }

        private static float Food(float u, float v)
        {
            // burger: top bun, patty, bottom bun
            float top = Mathf.Max(Circle(u, v, 0f, 0.02f, 0.5f), 0.12f - v);
            float patty = Box(u, v, 0.52f, 0.07f);
            float bottom = Box(u, v + 0.28f, 0.46f, 0.12f);
            return Mathf.Min(top, Mathf.Min(patty, bottom));
        }
    }
}
