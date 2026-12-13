using UnityEngine;

namespace FireSafety
{
    /// <summary>Spreading fire: transparent danger disc on the floor, the project's flame prefab, and flames that fill the disc.</summary>
    public sealed class FireVisual : MonoBehaviour
    {
        Transform zone;
        ParticleSystem flames;
        float emissionScale = 1f;
        float radius = 1f;

        public static FireVisual Create(Transform parent, Vector3 center, DrillVisualKit kit)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var fire = go.AddComponent<FireVisual>();

            fire.zone = Shapes.FloorDisc(go.transform, "DangerZone", kit.MakeZone(new Color(1f, 0.32f, 0.05f, 0.75f)), 0.012f).transform;

            if (kit.firePrefab != null)
            {
                Object.Instantiate(kit.firePrefab, center, Quaternion.identity, go.transform).name = "FlamesPrefab";
            }

            fire.flames = ParticleFactory.Flames(go.transform, center, kit.FireParticles);
            return fire;
        }

        public void SetRadius(float meters)
        {
            radius = Mathf.Max(0.1f, meters);
            zone.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            var shape = flames.shape;
            shape.radius = Mathf.Max(0.15f, radius * 0.7f);
            ApplyEmission();
        }

        public void SetEmissionScale(float scale)
        {
            emissionScale = scale;
            ApplyEmission();
        }

        void ApplyEmission()
        {
            var emission = flames.emission;
            emission.rateOverTime = (12f + 22f * radius * radius) * emissionScale;
        }
    }

    /// <summary>Descending smoke: a soft grey ceiling layer plus drifting smoke just under it, and the smoke prefab at the source.</summary>
    public sealed class SmokeVisual : MonoBehaviour
    {
        Transform layer;
        Transform driftRoot;
        ParticleSystem drift;
        float baseRate;

        public static SmokeVisual Create(Transform parent, RoomFrame frame, Vector3 sourcePosition, DrillVisualKit kit)
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(parent, false);
            var smoke = go.AddComponent<SmokeVisual>();

            Vector3 center = frame.ToWorld(0f, 0.5f);
            float size = frame.Length * 1.6f;

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "SmokeLayer";
            Shapes.StripCollider(quad);
            quad.transform.SetParent(go.transform, false);
            quad.transform.position = center;
            quad.transform.rotation = Quaternion.LookRotation(frame.Forward) * Quaternion.Euler(-90f, 0f, 0f);
            quad.transform.localScale = new Vector3(size, size, 1f);
            Shapes.SetMaterial(quad, kit.MakeSmokeLayer(new Color(0.30f, 0.31f, 0.34f, 0.55f)));
            smoke.layer = quad.transform;

            smoke.driftRoot = new GameObject("SmokeDrift").transform;
            smoke.driftRoot.SetParent(go.transform, false);
            smoke.driftRoot.position = center;
            smoke.driftRoot.rotation = quad.transform.rotation * Quaternion.Euler(90f, 0f, 0f);
            smoke.drift = ParticleFactory.Drift(smoke.driftRoot, frame.Length * 1.1f, kit.SmokeParticles);
            smoke.baseRate = 18f;

            if (kit.smokePrefab != null)
            {
                Object.Instantiate(kit.smokePrefab, sourcePosition, Quaternion.identity, go.transform).name = "SmokeSourcePrefab";
            }
            return smoke;
        }

        public void SetHeight(float worldY)
        {
            Vector3 p = layer.position;
            p.y = worldY;
            layer.position = p;

            Vector3 d = driftRoot.position;
            d.y = worldY - 0.15f;
            driftRoot.position = d;
        }

        public void SetEmissionScale(float scale)
        {
            var emission = drift.emission;
            emission.rateOverTime = baseRate * scale;
        }
    }

    /// <summary>Assembly point: green disc, a sign, and a progress ring filled while the learner holds position.</summary>
    public sealed class AssemblyVisual : MonoBehaviour
    {
        LineRenderer ring;
        float radius;
        const int Segments = 64;
        readonly Vector3[] points = new Vector3[Segments + 1];

        public static AssemblyVisual Create(Transform parent, Vector3 center, float radius, RoomFrame frame, DrillVisualKit kit)
        {
            var go = new GameObject("AssemblyPoint");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = frame.FacingDoorB;
            var a = go.AddComponent<AssemblyVisual>();
            a.radius = radius;

            var disc = Shapes.FloorDisc(go.transform, "Area", kit.MakeZone(new Color(0.15f, 0.9f, 0.4f, 0.7f)), 0.01f);
            disc.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);

            Material green = kit.Opaque(kit.exitGreenMaterial, new Color(0.1f, 0.75f, 0.3f));
            Shapes.Box(go.transform, "SignPost", new Vector3(0f, 0.75f, radius + 0.15f), new Vector3(0.05f, 1.5f, 0.05f), kit.Opaque(kit.metalMaterial, Color.gray));
            Shapes.Box(go.transform, "SignBoard", new Vector3(0f, 1.45f, radius + 0.15f), new Vector3(1.3f, 0.35f, 0.03f), green);
            Shapes.Label(go.transform, VN.AssemblySign, new Vector3(0f, 1.45f, radius + 0.13f), Quaternion.identity, 0.028f, Color.white, kit.Font);

            a.ring = new GameObject("ProgressRing").AddComponent<LineRenderer>();
            a.ring.transform.SetParent(go.transform, false);
            a.ring.useWorldSpace = false;
            a.ring.loop = false;
            a.ring.widthMultiplier = 0.06f;
            a.ring.material = kit.Opaque(kit.markerMaterial, new Color(1f, 0.85f, 0.1f));
            a.ring.positionCount = 0;
            for (int i = 0; i <= Segments; i++)
            {
                float ang = (i / (float)Segments) * Mathf.PI * 2f;
                a.points[i] = new Vector3(Mathf.Sin(ang) * (radius + 0.05f), 0.03f, Mathf.Cos(ang) * (radius + 0.05f));
            }
            return a;
        }

        public void SetProgress(float progress01)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(progress01 * Segments), 0, Segments) + 1;
            if (progress01 <= 0f) count = 0;
            ring.positionCount = count;
            for (int i = 0; i < count; i++) ring.SetPosition(i, points[i]);
        }
    }

    /// <summary>Particle systems built in code with transparent materials.</summary>
    public static class ParticleFactory
    {
        public static ParticleSystem Flames(Transform parent, Vector3 center, Material material)
        {
            var go = new GameObject("FlameParticles");
            go.transform.SetParent(parent, false);
            go.transform.position = center + Vector3.up * 0.05f;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.08f, 0.9f), new Color(1f, 0.85f, 0.2f, 0.85f));
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.05f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.5f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.05f), 0.6f), new GradientColorKey(new Color(0.4f, 0.1f, 0.05f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.3f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();
            return ps;
        }

        public static ParticleSystem Drift(Transform parent, float areaSize, Material material)
        {
            var go = new GameObject("DriftParticles");
            go.transform.SetParent(parent, false);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startColor = new Color(0.4f, 0.42f, 0.46f, 0.28f);
            main.maxParticles = 70;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 18f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(areaSize, 0.25f, areaSize);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();
            return ps;
        }
    }
}
