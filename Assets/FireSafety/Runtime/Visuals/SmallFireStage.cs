using System.Collections.Generic;
using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// AR visuals of the "small fire in the classroom" scenario (Kịch bản 4): a waste bin that smoulders then burns,
    /// flames that grow and shrink with the fire's strength, a second fire when it spreads, white smoke once it is out,
    /// the 4 kg ABC extinguisher on its spot near the door, the same extinguisher held in the lower part of the view
    /// once picked up (pin gone after it is pulled) and a cone of powder from the nozzle towards the centre of the view.
    /// </summary>
    public sealed class SmallFireStage
    {
        public Transform Root { get; private set; }
        public float FloorY { get; private set; }
        public Vector3 FirePoint { get; private set; }

        Transform bin;
        GameObject flamesRoot;
        readonly List<ParticleSystem> flames = new List<ParticleSystem>();
        readonly List<float> flameRates = new List<float>();
        Light fireLight;
        GameObject smoulder;
        GameObject whiteSmoke;
        GameObject spreadFire;

        GameObject wallExtinguisher;
        GameObject spot;
        Transform held;
        Transform heldPin;
        Transform heldLever;
        Transform heldGauge;
        Transform heldNozzle;
        Quaternion leverRest;
        Vector3 pinRest;
        Vector3 pinTravelLocal;     // pin's local offset when fully out
        float pinShown;             // smoothed 0..1 slide of the pin
        float pinGoneTimer;

        /// <summary>How far the safety pin slides out, as the meters it travels at full pull.</summary>
        public const float PinTravel = 0.05f;

        /// <summary>Rotation the learner adds by dragging on the close-up extinguisher (degrees about the view's up and right axes).</summary>
        public float ViewYaw { get; set; }
        public float ViewPitch { get; set; }

        // Close-up: the valve (gauge, pin, lever) sits at this point in front of the camera and the bottle turns around it.
        static readonly Vector3 InspectPivot = new Vector3(0f, -0.04f, 0.56f);
        static readonly Vector3 ValveOffset = new Vector3(0f, 0.45f, 0f);
        float inspectTime;

        /// <summary>Set by the director every frame while the learner drags the pin (0 = in, 1 = out).</summary>
        public float PinPull01 { get; set; }

        public enum Part { Gauge, Pin, Lever, Nozzle }
        ParticleSystem powder;
        Material powderMaterial;
        float leverAngle;
        bool pinGone;

        /// <param name="fire">Floor point of the burning bin.</param>
        /// <param name="extinguisher">Floor point under the extinguisher.</param>
        /// <param name="inward">Horizontal direction from the door into the room.</param>
        public static SmallFireStage Build(Transform parent, DrillVisualKit kit, Vector3 fire, Vector3 extinguisher, Vector3 inward)
        {
            var s = new SmallFireStage();
            var root = new GameObject("SmallFireStage").transform;
            root.SetParent(parent, false);
            s.Root = root;
            s.FloorY = fire.y;
            s.FirePoint = fire;
            s.powderMaterial = kit.SmokeParticles;
            inward.y = 0f;
            inward = inward.sqrMagnitude > 0.0001f ? inward.normalized : Vector3.forward;

            // Waste bin: dark open cylinder with a rim.
            Material binMat = MaterialUtil.CreateLit(new Color(0.18f, 0.19f, 0.21f));
            s.bin = new GameObject("WasteBin").transform;
            s.bin.SetParent(root, false);
            s.bin.position = fire;
            Shapes.Primitive(PrimitiveType.Cylinder, s.bin, "Body", new Vector3(0f, 0.2f, 0f), Quaternion.identity, new Vector3(0.32f, 0.2f, 0.32f), binMat);
            Shapes.Primitive(PrimitiveType.Cylinder, s.bin, "Rim", new Vector3(0f, 0.4f, 0f), Quaternion.identity, new Vector3(0.35f, 0.012f, 0.35f), binMat);

            // Flames on top of the bin (hidden while it only smoulders).
            s.flamesRoot = new GameObject("BinFlames");
            s.flamesRoot.transform.SetParent(root, false);
            s.flamesRoot.transform.position = fire + Vector3.up * 0.38f;
            if (kit.largeFlamesPrefab != null)
            {
                var f = Object.Instantiate(kit.largeFlamesPrefab, s.flamesRoot.transform.position, Quaternion.identity, s.flamesRoot.transform);
                f.name = "LargeFlames";
                f.transform.localScale = Vector3.one * 0.7f;
            }
            else
            {
                ParticleFactory.Flames(s.flamesRoot.transform, s.flamesRoot.transform.position, kit.FireParticles);
            }
            foreach (var ps in s.flamesRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                s.flames.Add(ps);
                s.flameRates.Add(ps.emission.rateOverTimeMultiplier);
            }
            s.fireLight = new GameObject("FireLight").AddComponent<Light>();
            s.fireLight.transform.SetParent(s.flamesRoot.transform, false);
            s.fireLight.transform.localPosition = Vector3.up * 0.4f;
            s.fireLight.type = LightType.Point;
            s.fireLight.color = new Color(1f, 0.55f, 0.2f);
            s.fireLight.range = 4f;
            s.fireLight.intensity = 0f;
            s.flamesRoot.SetActive(false);

            if (kit.smokePrefab != null)
            {
                s.smoulder = Object.Instantiate(kit.smokePrefab, fire + Vector3.up * 0.4f, Quaternion.identity, root);
                s.smoulder.name = "Smoulder";
                s.smoulder.transform.localScale = Vector3.one * 0.5f;
                s.whiteSmoke = Object.Instantiate(kit.smokePrefab, fire + Vector3.up * 0.4f, Quaternion.identity, root);
                s.whiteSmoke.name = "WhiteSmoke";
                s.whiteSmoke.transform.localScale = Vector3.one * 0.6f;
                foreach (var ps in s.whiteSmoke.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.startColor = new Color(0.92f, 0.92f, 0.9f, 0.55f);
                }
                s.whiteSmoke.SetActive(false);
            }

            // The extinguisher on its spot, front (label and gauge, the model's +Z after glTFast import) towards the room, with a yellow floor marker.
            Quaternion facingRoom = Quaternion.LookRotation(inward, Vector3.up);
            s.wallExtinguisher = SpawnExtinguisher(kit, root, extinguisher, facingRoom);
            s.spot = Props.Marker(root, "ExtinguisherSpot", extinguisher, new Color(1f, 0.85f, 0.1f), kit);
            return s;
        }

        /// <summary>The GLB model (front faces -Z after import), or the old prefab, or a red cylinder.</summary>
        static GameObject SpawnExtinguisher(DrillVisualKit kit, Transform parent, Vector3 pos, Quaternion rot)
        {
            if (kit.extinguisherModelPrefab != null)
            {
                var go = Object.Instantiate(kit.extinguisherModelPrefab, pos, rot, parent);
                go.name = "Extinguisher";
                return go;
            }
            return Props.Extinguisher(parent, pos, rot, kit);
        }

        /// <summary>Per frame: fire size, smoke, held extinguisher and powder.</summary>
        public void Sync(ExtinguisherDrill d, Camera cam, float time)
        {
            bool burning = d.FlamesShown && !d.FireOut;
            if (flamesRoot.activeSelf != burning) flamesRoot.SetActive(burning);
            if (burning)
            {
                float k = Mathf.Lerp(0.25f, 1f, d.FireStrength01);
                flamesRoot.transform.localScale = Vector3.one * k;
                for (int i = 0; i < flames.Count; i++)
                {
                    var em = flames[i].emission;
                    em.rateOverTimeMultiplier = flameRates[i] * Mathf.Lerp(0.3f, 1f, d.FireStrength01);
                }
                fireLight.intensity = (1.6f + 0.5f * Mathf.Sin(time * 9f) + 0.25f * Mathf.Sin(time * 23f)) * Mathf.Lerp(0.3f, 1f, d.FireStrength01);
            }
            if (smoulder != null)
            {
                bool smoking = !d.FireOut;
                if (smoulder.activeSelf != smoking) smoulder.SetActive(smoking);
            }
            if (whiteSmoke != null && whiteSmoke.activeSelf != d.FireOut) whiteSmoke.SetActive(d.FireOut);

            if (d.Spread && spreadFire == null && flames.Count > 0)
            {
                // The fire reaches the next desk, about a metre to the side.
                Vector3 side = Vector3.Cross(Vector3.up, (cam.transform.position - FirePoint).normalized);
                spreadFire = Object.Instantiate(flamesRoot, FirePoint + side * 1.0f + Vector3.up * 0.7f, Quaternion.identity, Root);
                spreadFire.name = "SpreadFire";
                spreadFire.transform.localScale = Vector3.one;
            }

            if (d.PickedUp && !d.LeftRoom) EnsureHeld(cam);
            if (held != null)
            {
                bool show = d.PickedUp && !d.LeftRoom && !d.Finished;
                if (held.gameObject.activeSelf != show) held.gameObject.SetActive(show);
                // Close to the camera and centred while the learner reads the gauge (front towards the view)
                // and pulls the pin (front turned to the right, so the pin comes out sideways), low on the screen otherwise.
                bool inspect = IsCloseUp(d) || (d.PinPulled && !pinGone && d.Phase != ExtinguisherPhase.MustLeave);
                inspectTime = inspect ? inspectTime + Time.deltaTime : 0f;
                Vector3 target;
                Quaternion turn;
                if (inspect)
                {
                    // Gauge step: front (gauge) towards the view. Pin step: front turned to the right, so the pin comes out sideways.
                    // The learner's drag adds yaw and pitch around the valve.
                    float baseYaw = d.CanCheckGauge ? 180f : 90f;
                    turn = Quaternion.Euler(ViewPitch, baseYaw + ViewYaw, 0f);
                    target = InspectPivot - turn * ValveOffset;
                }
                else
                {
                    turn = Quaternion.Euler(0f, 160f, 0f);
                    target = new Vector3(-0.05f, -0.66f, 0.55f);
                }
                held.localPosition = Vector3.Lerp(held.localPosition, target, 0.25f);
                held.localRotation = Quaternion.Slerp(held.localRotation, turn, 0.25f);
                SyncPin(d);
                if (heldLever != null)
                {
                    leverAngle = Mathf.MoveTowards(leverAngle, d.Spraying ? 7f : 0f, 60f * Time.deltaTime);
                    heldLever.localRotation = leverRest * Quaternion.Euler(0f, 0f, -leverAngle);
                }
            }
            if (powder != null)
            {
                var em = powder.emission;
                em.enabled = d.Spraying;
            }
        }

        void EnsureHeld(Camera cam)
        {
            if (held != null || wallExtinguisher == null) return;
            // The one on the wall goes into the learner's hands.
            wallExtinguisher.SetActive(false);
            if (spot != null) spot.SetActive(false);
            var copy = Object.Instantiate(wallExtinguisher, cam.transform, false);
            copy.SetActive(true);
            copy.name = "HeldExtinguisher";
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            held = copy.transform;
            held.localPosition = new Vector3(0f, -0.9f, 0.6f);
            held.localRotation = Quaternion.Euler(0f, -20f, 0f);
            held.localScale = Vector3.one;
            heldPin = FindDeep(held, "SafetyPin");
            heldLever = FindDeep(held, "Lever");
            heldGauge = FindDeep(held, "GaugeFace");
            heldNozzle = FindDeep(held, "NozzleTip") ?? FindDeep(held, "Nozzle");
            if (heldLever != null) leverRest = heldLever.localRotation;
            if (heldPin != null)
            {
                // The pin pulls out towards the model's front (its -Z after import), carrying ring and seal with it.
                pinRest = heldPin.localPosition;
                Transform parent = heldPin.parent != null ? heldPin.parent : held;
                pinTravelLocal = parent.InverseTransformVector(held.forward * PinTravel);
            }
            powder = MakePowder(cam.transform, powderMaterial);
        }

        /// <summary>Slides the pin with the learner's finger; once pulled it slides all the way out, drops and disappears.</summary>
        void SyncPin(ExtinguisherDrill d)
        {
            if (heldPin == null || pinGone) return;
            if (d.PinPulled)
            {
                pinGoneTimer += Time.deltaTime;
                pinShown = Mathf.MoveTowards(pinShown, 1.4f, 3f * Time.deltaTime);
                float drop = Mathf.Max(0f, pinGoneTimer - 0.25f);
                heldPin.localPosition = pinRest + pinTravelLocal * pinShown
                    + (heldPin.parent != null ? heldPin.parent.InverseTransformVector(Vector3.down * (1.5f * drop * drop)) : Vector3.zero);
                if (pinGoneTimer > 0.8f)
                {
                    pinGone = true;
                    heldPin.gameObject.SetActive(false);
                }
                return;
            }
            pinShown = Mathf.Lerp(pinShown, Mathf.Clamp01(PinPull01), 0.5f);
            heldPin.localPosition = pinRest + pinTravelLocal * pinShown;
        }

        /// <summary>Screen position (pixels) of a part of the held extinguisher, false when it is not in front of the camera.</summary>
        public bool TryPartScreen(Camera cam, Part part, out Vector2 screen)
        {
            screen = default;
            if (held == null || !held.gameObject.activeInHierarchy) return false;
            Transform t = part == Part.Gauge ? heldGauge : part == Part.Pin ? heldPin : part == Part.Lever ? heldLever : heldNozzle;
            if (t == null || !t.gameObject.activeInHierarchy) return false;
            Vector3 world = t.position;
            var r = t.GetComponent<Renderer>();
            if (r != null) world = r.bounds.center;
            if (part == Part.Pin) world += held.forward * 0.02f; // the ring end, where a finger takes it
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0.01f) return false;
            screen = new Vector2(sp.x, sp.y);
            return true;
        }

        /// <summary>Screen vector (pixels) the pin travels from fully in to fully out, for turning a finger drag into pull.</summary>
        public bool TryPinScreenTravel(Camera cam, out Vector2 travel)
        {
            travel = default;
            if (heldPin == null || held == null) return false;
            Vector3 a = cam.WorldToScreenPoint(heldPin.position);
            Vector3 b = cam.WorldToScreenPoint(heldPin.position + held.forward * PinTravel);
            if (a.z <= 0.01f || b.z <= 0.01f) return false;
            travel = new Vector2(b.x - a.x, b.y - a.y);
            return true;
        }

        /// <summary>True while the held extinguisher is close up (gauge and pin steps) and has nearly reached that pose.</summary>
        public bool InspectReady(ExtinguisherDrill d)
        {
            if (held == null || !held.gameObject.activeInHierarchy) return false;
            return IsCloseUp(d) && inspectTime > 0.4f;
        }

        /// <summary>Gauge and pin steps, unless the fire has spread and the learner must leave.</summary>
        public static bool IsCloseUp(ExtinguisherDrill d)
        {
            return (d.CanCheckGauge || d.CanPullPin) && d.Phase != ExtinguisherPhase.MustLeave;
        }

        /// <summary>White powder cone from just below the view centre, straight ahead.</summary>
        static ParticleSystem MakePowder(Transform cam, Material material)
        {
            var go = new GameObject("Powder");
            go.transform.SetParent(cam, false);
            go.transform.localPosition = new Vector3(0f, -0.18f, 0.35f);
            go.transform.localRotation = Quaternion.Euler(-4f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
            main.startColor = new Color(0.97f, 0.97f, 0.95f, 0.75f);
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.15f;
            var emission = ps.emission;
            emission.rateOverTime = 260f;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7f;
            shape.radius = 0.02f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 3f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        public void SetEmissionScale(float k)
        {
            for (int i = 0; i < flames.Count; i++)
            {
                var em = flames[i].emission;
                em.rateOverTimeMultiplier = flameRates[i] * k;
            }
        }

        public void Destroy()
        {
            if (held != null) Object.Destroy(held.gameObject);
            if (powder != null) Object.Destroy(powder.gameObject);
            if (Root != null) Object.Destroy(Root.gameObject);
        }
    }
}
