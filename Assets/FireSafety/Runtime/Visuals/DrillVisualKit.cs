using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// Prefabs and material assets used to dress the scenario. Materials are assets (made by
    /// Fire Safety > Build Scenario 1 Scene) so their transparent shader variants are kept in device builds.
    /// </summary>
    public sealed class DrillVisualKit : MonoBehaviour
    {
        [Header("Prefabs (Assets/Prefabs)")]
        public GameObject firePrefab;
        public GameObject smokePrefab;
        public GameObject exitSignPrefab;
        public GameObject extinguisherPrefab;
        [Tooltip("Realistic flames for the corridor fire (Particle Pack LargeFlames).")]
        public GameObject largeFlamesPrefab;
        [Tooltip("VirtualHand.glb: HandFlat (back of the hand) and HandGrip (fist on a lever).")]
        public GameObject handPrefab;
        [Tooltip("FireExtinguisher_ABC4.glb: 4 kg ABC powder extinguisher with separate SafetyPin and Lever (Kịch bản 1).")]
        public GameObject extinguisherModelPrefab;

        [Header("Transparent materials (URP Unlit / Particles)")]
        public Material zoneMaterial;
        public Material smokeLayerMaterial;
        public Material fireParticleMaterial;
        public Material smokeParticleMaterial;

        [Header("Opaque materials (URP Lit)")]
        public Material woodMaterial;
        public Material metalMaterial;
        public Material fabricMaterial;
        public Material doorMaterial;
        public Material exitGreenMaterial;
        public Material markerMaterial;

        Texture2D zoneTexture;
        Texture2D softTexture;
        Font font;

        public Texture2D ZoneTexture => zoneTexture != null ? zoneTexture : (zoneTexture = TextureFactory.ZoneDisc(128));
        public Texture2D SoftTexture => softTexture != null ? softTexture : (softTexture = TextureFactory.SoftDot(64));
        public Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>A transparent floor disc material with a soft edge ring.</summary>
        public Material MakeZone(Color color)
        {
            Material m = zoneMaterial != null ? new Material(zoneMaterial) : MaterialUtil.CreateTransparentUnlit();
            MaterialUtil.SetTexture(m, ZoneTexture);
            MaterialUtil.SetColor(m, color);
            return m;
        }

        public Material MakeSmokeLayer(Color color)
        {
            Material m = smokeLayerMaterial != null ? new Material(smokeLayerMaterial) : MaterialUtil.CreateTransparentUnlit();
            MaterialUtil.SetTexture(m, SoftTexture);
            MaterialUtil.SetColor(m, color);
            return m;
        }

        public Material Opaque(Material asset, Color fallbackColor)
        {
            if (asset != null) return asset;
            return MaterialUtil.CreateLit(fallbackColor);
        }

        public Material FireParticles => fireParticleMaterial != null ? fireParticleMaterial : MaterialUtil.CreateParticles(SoftTexture, true);
        public Material SmokeParticles => smokeParticleMaterial != null ? smokeParticleMaterial : MaterialUtil.CreateParticles(SoftTexture, false);
    }

    /// <summary>Runtime fallbacks and helpers for URP materials.</summary>
    public static class MaterialUtil
    {
        public static void SetColor(Material m, Color c)
        {
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        }

        public static void SetTexture(Material m, Texture tex)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        /// <summary>URP Unlit set to Transparent / Alpha blend, double sided, no depth write.</summary>
        public static void MakeTransparent(Material m)
        {
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        public static Material CreateTransparentUnlit()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            var m = new Material(s);
            MakeTransparent(m);
            return m;
        }

        public static Material CreateParticles(Texture tex, bool additive)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            var m = new Material(s);
            MakeTransparent(m);
            if (additive)
            {
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            }
            SetTexture(m, tex);
            return m;
        }

        public static Material CreateLit(Color c)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            var m = new Material(s);
            SetColor(m, c);
            return m;
        }
    }

    /// <summary>Small procedural textures created once at runtime.</summary>
    public static class TextureFactory
    {
        /// <summary>Disc: faint fill, brighter ring near the edge, transparent outside.</summary>
        public static Texture2D ZoneDisc(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a;
                    if (d > 1f) a = 0f;
                    else
                    {
                        float fill = 0.25f + 0.25f * d;
                        float ring = Mathf.Exp(-Mathf.Pow((d - 0.93f) / 0.05f, 2f));
                        a = Mathf.Clamp01(fill + ring * 0.75f) * Mathf.Clamp01((1f - d) / 0.03f);
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>Soft round dot, white with alpha falloff.</summary>
        public static Texture2D SoftDot(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>Screen vignette: transparent centre, dark edges.</summary>
        public static Texture2D Vignette(int size) => Vignette(size, new Color32(20, 20, 24, 255));

        public static Texture2D Vignette(int size, Color32 rgb)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1.15f, d));
                    px[y * size + x] = new Color32(rgb.r, rgb.g, rgb.b, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}
