using UnityEngine;

namespace FireSafety
{
    public static class HudPalette
    {
        public static readonly Color Safe = new Color(0.09f, 0.55f, 0.29f, 1f);
        public static readonly Color Danger = new Color(0.80f, 0.20f, 0.13f, 1f);
        public static readonly Color Warn = new Color(0.96f, 0.66f, 0.14f, 1f);
        public static readonly Color Info = new Color(0.17f, 0.47f, 0.86f, 1f);
        public static readonly Color Neutral = new Color(0.30f, 0.33f, 0.37f, 1f);

        public static readonly Color Panel = new Color(0.04f, 0.05f, 0.07f, 0.55f);
        /// <summary>Top bar: dark enough for white text over a bright classroom, still shows the room through it.</summary>
        public static readonly Color Bar = new Color(0.05f, 0.06f, 0.08f, 0.72f);
        public static readonly Color PanelStrong = new Color(0.07f, 0.08f, 0.10f, 0.92f);
        public static readonly Color Text = new Color(0.97f, 0.97f, 0.96f, 1f);
        public static readonly Color TextDim = new Color(0.78f, 0.80f, 0.83f, 1f);
        public static readonly Color TextOnWarn = new Color(0.12f, 0.09f, 0.03f, 1f);

        public static Color For(HudTone tone)
        {
            switch (tone)
            {
                case HudTone.Safe: return Safe;
                case HudTone.Warn: return Warn;
                case HudTone.Danger: return Danger;
                case HudTone.Neutral: return Neutral;
                default: return Info;
            }
        }

        /// <summary>Text colour that reads on a filled background of this tone.</summary>
        public static Color TextOn(HudTone tone)
        {
            return tone == HudTone.Warn ? TextOnWarn : Text;
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }

    /// <summary>White shapes made once at runtime and tinted by Image.color, so the HUD needs no image assets.</summary>
    public static class HudSprites
    {
        static Sprite rounded, circle, ring, check, cross, star, arrow, dotRing;

        /// <summary>Rounded rectangle for 9-slice Images (corner radius 32 px at pixelsPerUnitMultiplier 1).</summary>
        public static Sprite Rounded => rounded != null ? rounded : (rounded = MakeRounded(128, 32));
        public static Sprite Circle => circle != null ? circle : (circle = Make(256, (x, y) => Disc(x, y, 0.5f)));
        /// <summary>Ring for radial-fill progress (Image.Type.Filled, Radial360).</summary>
        public static Sprite Ring => ring != null ? ring : (ring = Make(256, (x, y) => RingAlpha(x, y, 0.5f, 0.07f)));
        public static Sprite DotRing => dotRing != null ? dotRing : (dotRing = Make(64, (x, y) => RingAlpha(x, y, 0.46f, 0.12f)));
        public static Sprite Check => check != null ? check : (check = Make(128, CheckAlpha));
        public static Sprite Cross => cross != null ? cross : (cross = Make(128, CrossAlpha));
        public static Sprite Star => star != null ? star : (star = Make(128, StarAlpha));
        public static Sprite Arrow => arrow != null ? arrow : (arrow = Make(128, ArrowAlpha));

        delegate float Shape(float x, float y);

        static Sprite Make(int n, Shape shape)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "HudShape"
            };
            var px = new Color32[n * n];
            // Anti-aliasing: 4 samples per pixel.
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float a = 0f;
                    for (int s = 0; s < 4; s++)
                    {
                        float u = (x + 0.25f + 0.5f * (s & 1)) / n;
                        float v = (y + 0.25f + 0.5f * (s >> 1)) / n;
                        a += shape(u, v);
                    }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a * 0.25f) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static Sprite MakeRounded(int n, int radius)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "HudRounded"
            };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, n - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, n - radius);
                    float d = Mathf.Sqrt(Sq(x + 0.5f - cx) + Sq(y + 0.5f - cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        static float Sq(float v) => v * v;

        static float Disc(float x, float y, float r)
        {
            float d = Mathf.Sqrt(Sq(x - 0.5f) + Sq(y - 0.5f));
            return d <= r ? 1f : 0f;
        }

        static float RingAlpha(float x, float y, float outer, float width)
        {
            float d = Mathf.Sqrt(Sq(x - 0.5f) + Sq(y - 0.5f));
            return d <= outer && d >= outer - width ? 1f : 0f;
        }

        static float SegmentDistance(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
            return Mathf.Sqrt(Sq(px - (ax + t * dx)) + Sq(py - (ay + t * dy)));
        }

        static float CheckAlpha(float x, float y)
        {
            float d = Mathf.Min(SegmentDistance(x, y, 0.18f, 0.52f, 0.42f, 0.28f), SegmentDistance(x, y, 0.42f, 0.28f, 0.84f, 0.74f));
            return d <= 0.07f ? 1f : 0f;
        }

        static float CrossAlpha(float x, float y)
        {
            float d = Mathf.Min(SegmentDistance(x, y, 0.22f, 0.22f, 0.78f, 0.78f), SegmentDistance(x, y, 0.22f, 0.78f, 0.78f, 0.22f));
            return d <= 0.07f ? 1f : 0f;
        }

        static float StarAlpha(float x, float y)
        {
            // Five-pointed star: point-in-polygon on 10 vertices.
            const int n = 10;
            var vx = new float[n];
            var vy = new float[n];
            for (int i = 0; i < n; i++)
            {
                float r = (i % 2 == 0) ? 0.48f : 0.2f;
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                vx[i] = 0.5f + r * Mathf.Cos(a);
                vy[i] = 0.47f + r * Mathf.Sin(a);
            }
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                if ((vy[i] > y) != (vy[j] > y) && x < (vx[j] - vx[i]) * (y - vy[i]) / (vy[j] - vy[i]) + vx[i]) inside = !inside;
            }
            return inside ? 1f : 0f;
        }

        static float ArrowAlpha(float x, float y)
        {
            float u = x - 0.5f;
            bool head = y >= 0.45f && y <= 0.95f && Mathf.Abs(u) <= (0.95f - y) * 0.9f;
            bool shaft = y >= 0.08f && y < 0.47f && Mathf.Abs(u) <= 0.12f;
            return head || shaft ? 1f : 0f;
        }
    }
}
