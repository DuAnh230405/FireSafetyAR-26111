using System.Collections.Generic;
using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// AR visuals of the "small fire in the classroom" scenario (Kịch bản 1): a waste bin that smoulders then burns,
    /// flames that grow and shrink with the fire's strength, a second fire when it spreads, white smoke once it is out,
    /// the 4 kg ABC extinguisher on its spot near the door, the same extinguisher held in the lower part of the view
    /// once picked up (pin gone after it is pulled) and a cone of powder from the nozzle towards the centre of the view.
    /// </summary>
    public sealed class SmallFireStage
    {
        public Transform Root { get; private set; }
        /// <summary>Follows the AR anchor the stage hangs on.</summary>
        public Vector3 FirePoint => bin.position;

        Transform bin;
        GameObject flamesRoot;
        readonly List<ParticleSystem> flames = new List<ParticleSystem>();
        readonly List<float> flameRates = new List<float>();
        float perfScale = 1f;       // performance mode: fewer particles
        bool redGauge;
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
        /// <summary>The learner is reading the needle: bring the gauge closer.</summary>
        public bool ZoomGauge { get; set; }

        // Close-up: the valve (gauge, pin, lever) sits at this point in front of the camera and the bottle turns around it.
        static readonly Vector3 InspectPivot = new Vector3(0f, -0.04f, 0.56f);
        // Closer while the learner pulls the pin or reads the needle.
        static readonly Vector3 PinPivot = new Vector3(-0.02f, -0.03f, 0.4f);
        static readonly Vector3 GaugePivot = new Vector3(0f, -0.03f, 0.36f);
        const float PinYaw = 130f;      // front turned half to the right: the ring shows as a ring and comes out sideways
        static readonly Vector3 ValveOffset = new Vector3(0f, 0.45f, 0f);
        float inspectTime;

        /// <summary>Set by the director every frame while the learner drags the pin (0 = in, 1 = out).</summary>
        public float PinPull01 { get; set; }

        public enum Part { Gauge, Pin, Lever, Nozzle }
        // Spraying: the nozzle is in view, joined to the bottle by a hose; powder leaves the nozzle and billows at the base.
        Transform nozzle;
        LineRenderer hose;
        ParticleSystem impact;
        Transform residue;
        Material residueMaterial;
        Renderer ember;
        float burnTime;
        static readonly Vector3 NozzlePose = new Vector3(0.015f, -0.155f, 0.46f);
        ParticleSystem powder;
        Material powderMaterial;
        float leverAngle;
        bool pinGone;

        /// <param name="fire">Floor point of the burning bin.</param>
        /// <param name="extinguisher">Floor point under the extinguisher.</param>
        /// <param name="inward">Horizontal direction from the door into the room.</param>
        public static SmallFireStage Build(Transform parent, DrillVisualKit kit, Vector3 fire, Vector3 extinguisher, Vector3 inward,
            FireSituation situation = FireSituation.SmallFire)
        {
            var s = new SmallFireStage();
            s.redGauge = situation == FireSituation.LowPressure;
            var root = new GameObject("SmallFireStage").transform;
            root.SetParent(parent, false);
            s.Root = root;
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

            var embers = Shapes.Primitive(PrimitiveType.Cylinder, s.bin, "Embers", new Vector3(0f, 0.408f, 0f), Quaternion.identity, new Vector3(0.28f, 0.008f, 0.28f), MaterialUtil.CreateLit(Color.black));
            s.ember = embers.GetComponent<Renderer>();

            // White powder settling around the bin, more of it the longer the base is hit.
            s.residueMaterial = kit.MakeSmokeLayer(new Color(0.96f, 0.96f, 0.94f, 0f));
            s.residue = Shapes.FloorDisc(s.bin, "PowderOnFloor", s.residueMaterial, 0.012f).transform;
            s.residue.gameObject.SetActive(false);
            s.impact = MakeImpact(s.bin, kit.SmokeParticles);

            // Flames on top of the bin (hidden while it only smoulders).
            s.flamesRoot = new GameObject("BinFlames");
            s.flamesRoot.transform.SetParent(root, false);
            s.flamesRoot.transform.position = fire + Vector3.up * 0.38f;
            if (kit.largeFlamesPrefab != null)
            {
                var f = Object.Instantiate(kit.largeFlamesPrefab, s.flamesRoot.transform.position, Quaternion.identity, s.flamesRoot.transform);
                f.name = "LargeFlames";
                f.transform.localScale = Vector3.one * 0.22f;   // about as wide as the bin; a large fire is scaled up in Sync
            }
            else
            {
                ParticleFactory.Flames(s.flamesRoot.transform, s.flamesRoot.transform.position, kit.FireParticles);
            }
            foreach (var ps in s.flamesRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                // The particle pack uses Local scaling, which ignores the size set on the parent (growing, dying down, large fire).
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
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

            // Smoke rises from the bin itself: dark while something still burns inside, thin and white once it is really out.
            s.smoulder = MakePlume(s.bin, "Smoulder", kit.SmokeParticles, new Color(0.1f, 0.1f, 0.11f, 0.75f), 16f, 1f);
            s.whiteSmoke = MakePlume(s.bin, "WhiteSmoke", kit.SmokeParticles, new Color(0.97f, 0.97f, 0.98f, 0.4f), 7f, 0.7f);
            s.whiteSmoke.SetActive(false);

            // The extinguisher on its spot, front (label and gauge, the model's +Z after glTFast import) towards the room, with a yellow floor marker.
            Quaternion facingRoom = Quaternion.LookRotation(inward, Vector3.up);
            s.wallExtinguisher = SpawnExtinguisher(kit, root, extinguisher, facingRoom);
            if (s.redGauge) ShowRedGauge(FindDeep(s.wallExtinguisher.transform, "GaugeFace"));
            s.spot = Props.Marker(root, "ExtinguisherSpot", extinguisher, new Color(1f, 0.85f, 0.1f), kit);
            return s;
        }

        /// <summary>Swaps the dial picture for the one with the needle in the red zone.</summary>
        static void ShowRedGauge(Transform face)
        {
            var r = face != null ? face.GetComponent<Renderer>() : null;
            var tex = Resources.Load<Texture2D>("gauge_red");
            if (r == null || tex == null)
            {
                Debug.LogWarning("[FireSafety] Red gauge picture missing.");
                return;
            }
            Material m = r.material;
            // glTFast shaders name the base texture baseColorTexture; URP Lit uses _BaseMap.
            if (m.HasProperty("baseColorTexture")) m.SetTexture("baseColorTexture", tex);
            MaterialUtil.SetTexture(m, tex);
        }

        /// <summary>The GLB model (front faces +Z after import), or the old prefab, or a red cylinder.</summary>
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
            bool inRoom = !d.LeftRoom;      // outside, behind the closed door, the fire is no longer seen
            bool burning = d.FlamesShown && !d.FireOut && inRoom;
            if (flamesRoot.activeSelf != burning) flamesRoot.SetActive(burning);
            if (burning)
            {
                // Catches quickly at first, then keeps growing until it spreads.
                burnTime += Time.deltaTime;
                float growth = Mathf.Lerp(0.5f, 1f, Mathf.SmoothStep(0f, 1f, burnTime / 4f)) * Mathf.Lerp(1f, 1.3f, d.SpreadProgress01);
                float k = growth * Mathf.Lerp(0.25f, 1f, d.FireStrength01) * (d.Situation == FireSituation.LargeFire ? LargeFireScale : 1f);
                flamesRoot.transform.localScale = Vector3.one * k;
                for (int i = 0; i < flames.Count; i++)
                {
                    var em = flames[i].emission;
                    em.rateOverTimeMultiplier = flameRates[i] * perfScale * Mathf.Lerp(0.3f, 1f, d.FireStrength01);
                }
                fireLight.intensity = (1.6f + 0.5f * Mathf.Sin(time * 9f) + 0.25f * Mathf.Sin(time * 23f)) * Mathf.Lerp(0.3f, 1f, d.FireStrength01);
            }
            else
            {
                burnTime = 0f;
            }
            if (ember != null)
            {
                float glow = !inRoom ? 0f : burning ? 1f : d.EmbersLeft || !d.FlamesShown ? 0.65f + 0.35f * Mathf.Sin(time * 5f) : 0f;
                MaterialUtil.SetColor(ember.sharedMaterial, Color.Lerp(new Color(0.05f, 0.05f, 0.05f), new Color(1f, 0.32f, 0.05f), glow));
            }
            if (smoulder != null)
            {
                // Dark smoke after the flames are gone is the sign that it can burn again.
                bool smoking = inRoom && (!d.FireOut || d.EmbersLeft);
                if (smoulder.activeSelf != smoking) smoulder.SetActive(smoking);
            }
            bool white = d.FireOut && !d.EmbersLeft;
            if (whiteSmoke != null && whiteSmoke.activeSelf != white) whiteSmoke.SetActive(white);

            if ((d.Spread || (burning && d.Situation == FireSituation.LargeFire)) && spreadFire == null && flames.Count > 0)
            {
                // The fire reaches the next desk, about a metre to the side (a large fire is there from the start).
                Vector3 side = Vector3.Cross(Vector3.up, (cam.transform.position - FirePoint).normalized);
                spreadFire = Object.Instantiate(flamesRoot, FirePoint + side * 1.0f + Vector3.up * 0.7f, Quaternion.identity, Root);
                spreadFire.name = "SpreadFire";
                spreadFire.transform.localScale = Vector3.one * (d.Situation == FireSituation.LargeFire ? LargeFireScale * 0.8f : 1.8f);
            }

            if (spreadFire != null && spreadFire.activeSelf != inRoom) spreadFire.SetActive(inRoom);

            if (d.HoldsUsableExtinguisher) EnsureHeld(cam);
            else if (d.PickedUp && held == null && wallExtinguisher != null) wallExtinguisher.SetActive(false);
            if (held != null)
            {
                // Put down when it is of no use (red gauge, fire too large).
                bool show = d.HoldsUsableExtinguisher && !d.Finished;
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
                    float baseYaw = d.CanCheckGauge ? 180f : PinYaw;
                    Vector3 pivot = !d.CanCheckGauge ? PinPivot : ZoomGauge ? GaugePivot : InspectPivot;
                    turn = Quaternion.Euler(ViewPitch, baseYaw + ViewYaw, 0f);
                    target = pivot - turn * ValveOffset;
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
            SyncNozzle(d, cam, time);
            if (powder != null)
            {
                var em = powder.emission;
                em.enabled = d.Spraying;
            }
            if (impact != null)
            {
                var em = impact.emission;
                em.enabled = d.HittingBase;
            }
            if (residue != null && d.BaseSeconds > 0f)
            {
                if (!residue.gameObject.activeSelf) residue.gameObject.SetActive(true);
                float r = Mathf.Lerp(0.9f, 2.4f, Mathf.Clamp01(d.BaseSeconds / 5f));
                residue.localScale = new Vector3(r, r, 1f);
                MaterialUtil.SetColor(residueMaterial, new Color(0.96f, 0.96f, 0.94f, Mathf.Clamp01(d.BaseSeconds / 3f) * 0.9f));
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
                // The pin pulls out towards the model's front (its +Z after import), carrying ring and seal with it.
                pinRest = heldPin.localPosition;
                Transform parent = heldPin.parent != null ? heldPin.parent : held;
                pinTravelLocal = parent.InverseTransformVector(held.forward * PinTravel);
            }
            BuildNozzle(cam);
            powder = MakePowder(cam.transform, powderMaterial);
        }

        /// <summary>A copy of the nozzle in the lower part of the view, with a hose down to the bottle.</summary>
        void BuildNozzle(Camera cam)
        {
            Transform source = FindDeep(held, "Nozzle");
            if (source == null) return;
            nozzle = new GameObject("HeldNozzle").transform;
            nozzle.SetParent(cam.transform, false);
            nozzle.localPosition = NozzlePose + Vector3.down * 0.25f;
            // The model's nozzle points down (-Y); turn the copy so that it points along the holder's +Z.
            var copy = Object.Instantiate(source.gameObject, nozzle, false).transform;
            copy.name = "NozzleModel";
            copy.localPosition = Vector3.zero;
            copy.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            copy.localScale = Vector3.one * 1.25f;

            hose = new GameObject("HeldHose").AddComponent<LineRenderer>();
            hose.transform.SetParent(cam.transform, false);
            hose.useWorldSpace = false;
            hose.positionCount = 14;
            hose.widthMultiplier = 0.015f;
            hose.numCapVertices = 3;
            hose.numCornerVertices = 3;
            hose.sharedMaterial = MaterialUtil.CreateLit(new Color(0.06f, 0.06f, 0.07f));
            hose.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ferrule = FindDeep(held, "HoseFerrule");
            var fr = ferrule != null ? ferrule.GetComponent<Renderer>() : null;
            // Measured from the model, whichever way the importer mirrored it.
            hosePort = held.InverseTransformPoint(fr != null ? fr.bounds.center : held.TransformPoint(new Vector3(0.05f, 0.445f, 0f)));
            foreach (string part in new[] { "Nozzle", "Hose", "HoseClip" })
            {
                Transform t = FindDeep(held, part);
                if (t != null) modelHose.Add(t.gameObject);
            }
            SetNozzleShown(false);
        }

        const float LargeFireScale = 2.8f;
        Vector3 hosePort;
        readonly List<GameObject> modelHose = new List<GameObject>();
        bool nozzleShown = true;

        void SetNozzleShown(bool on)
        {
            if (nozzleShown == on) return;
            nozzleShown = on;
            nozzle.gameObject.SetActive(on);
            hose.gameObject.SetActive(on);
            foreach (var go in modelHose) go.SetActive(!on);
        }

        /// <summary>Once the pin is out the nozzle comes up, follows the aim with a slight kick, and the powder starts at its mouth.</summary>
        void SyncNozzle(ExtinguisherDrill d, Camera cam, float time)
        {
            if (nozzle == null) return;
            bool ready = d.PinPulled && pinGone && d.HoldsUsableExtinguisher && !d.Finished;
            SetNozzleShown(ready);
            if (!ready) return;
            Vector3 kick = d.Spraying ? new Vector3(Mathf.Sin(time * 61f), Mathf.Sin(time * 47f), Mathf.Sin(time * 53f)) * 0.0016f : Vector3.zero;
            nozzle.localPosition = Vector3.Lerp(nozzle.localPosition, NozzlePose + kick, 0.25f);
            // Towards the middle of the view at the fire's distance: the powder goes where the crosshair is.
            Vector3 aim = Vector3.forward * Mathf.Clamp(d.FireDistance * 1.15f, 1.2f, 3.5f);
            Quaternion look = Quaternion.LookRotation(aim - nozzle.localPosition, Vector3.up);
            nozzle.localRotation = look;
            if (powder != null)
            {
                powder.transform.localPosition = nozzle.localPosition + look * new Vector3(0f, 0f, 0.1f);
                powder.transform.localRotation = look;
            }
            // Hose: from the back of the nozzle, sagging, to the valve.
            Vector3 a = nozzle.localPosition;
            Vector3 b = cam.transform.InverseTransformPoint(held.TransformPoint(hosePort));
            Vector3 outward = cam.transform.InverseTransformDirection(held.TransformDirection(new Vector3(Mathf.Sign(hosePort.x), 0f, 0f)));
            Vector3 c1 = a - look * Vector3.forward * 0.12f + outward * 0.06f + Vector3.down * 0.05f;
            Vector3 c2 = b + outward * 0.13f + Vector3.down * 0.02f;
            for (int i = 0; i < hose.positionCount; i++)
            {
                float t = i / (hose.positionCount - 1f), u = 1f - t;
                hose.SetPosition(i, u * u * u * a + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * b);
            }
        }

        /// <summary>A column of smoke rising from the mouth of the bin and widening as it goes.</summary>
        static GameObject MakePlume(Transform parent, string name, Material material, Color color, float rate, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f * scale, 0.75f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f * scale, 0.32f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = color;
            main.maxParticles = 70;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = 0.09f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 3f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return go;
        }

        /// <summary>White cloud rolling out from the foot of the bin while the base is hit.</summary>
        static ParticleSystem MakeImpact(Transform parent, Material material)
        {
            var go = new GameObject("PowderImpact");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new Color(0.97f, 0.97f, 0.95f, 0.5f);
            main.maxParticles = 80;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 35f;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = 0.15f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.8f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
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
            if (part == Part.Pin) world += held.forward * 0.036f + held.up * 0.008f; // the ring end, where a finger takes it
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
            shape.angle = 6f;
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

        /// <summary>Performance mode: Sync applies it on top of the fire's strength.</summary>
        public void SetEmissionScale(float k)
        {
            perfScale = Mathf.Clamp(k, 0.1f, 1f);
            if (powder == null) return;
            var em = powder.emission;
            em.rateOverTime = 260f * perfScale;
        }

        /// <summary>Screen position of the extinguisher on its spot and its half height in pixels, for taking it with a touch.</summary>
        public bool TryWallScreen(Camera cam, out Vector2 center, out float halfHeight)
        {
            center = default;
            halfHeight = 0f;
            if (wallExtinguisher == null || !wallExtinguisher.activeInHierarchy) return false;
            Vector3 foot = wallExtinguisher.transform.position;
            Vector3 a = cam.WorldToScreenPoint(foot);
            Vector3 b = cam.WorldToScreenPoint(foot + Vector3.up * 0.55f);
            if (a.z <= 0.05f || b.z <= 0.05f) return false;
            center = new Vector2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f);
            halfHeight = Vector2.Distance(a, b) * 0.5f;
            return true;
        }

#if UNITY_EDITOR
        /// <summary>Editor snapshots run without frame time, so the pin's fall is skipped.</summary>
        public void SkipPinForPreview()
        {
            pinGone = true;
            burnTime = 4f;
        }
#endif

        public void Destroy()
        {
            if (held != null) Object.Destroy(held.gameObject);
            if (powder != null) Object.Destroy(powder.gameObject);
            if (nozzle != null) Object.Destroy(nozzle.gameObject);
            if (hose != null) Object.Destroy(hose.gameObject);
            if (Root != null) Object.Destroy(Root.gameObject);
        }
    }
}
