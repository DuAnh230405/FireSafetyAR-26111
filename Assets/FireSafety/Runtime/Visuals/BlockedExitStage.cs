using System.Collections.Generic;
using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// AR visuals of the "only exit blocked" scenario, placed from the openings the learner marked:
    /// realistic flames and a flickering light in the corridor behind the door (seen through the glass door),
    /// a hot glow on the door, a red-hot door handle, smoke seeping under the door, a rolled towel that grows
    /// in while the learner seals the gap, a crossed-out EXIT sign, panes on corridor windows once closed,
    /// the smoke layer and a beacon (light pillar + floor ring) over the place the guide points at.
    /// </summary>
    public sealed class BlockedExitStage
    {
        public Transform Root { get; private set; }
        public float FloorY { get; private set; }
        public Vector3 FirePosition { get; private set; }

        GameObject fireRoot;
        readonly List<ParticleSystem> flames = new List<ParticleSystem>();
        readonly List<float> flameRates = new List<float>();
        Light fireLight;
        SmokeVisual smoke;
        readonly List<ParticleSystem> doorSmoke = new List<ParticleSystem>();
        bool doorSmokeOn;

        GameObject doorHeat;
        Material heatMaterial;
        Material heatPanelMaterial;
        Material handleMaterial;
        Material handleHaloMaterial;
        Transform handleHalo;
        Transform handleRoot;
        Transform leverPivot;
        float handleTowardCenter = 1f;
        Vector3 doorInward;
        Transform flatHand;
        Transform gripHand;
        float flatPress;
        Transform towel;
        float towelLength;
        GameObject exitCross;
        readonly List<GameObject> corridorPanes = new List<GameObject>();

        Transform beacon;
        Transform beaconGem;
        Material beaconRingMaterial;
        Material beaconGemMaterial;
        GuideKind beaconKind = (GuideKind)(-1);

        /// <summary>What the virtual hand is doing at the door handle.</summary>
        public enum HandPose { None, BackOfHand, Grip }

        /// <summary>Middle of the handle's lever, for touch tests.</summary>
        public Vector3 HandleCenter => leverPivot != null ? leverPivot.TransformPoint(new Vector3(0.05f * handleTowardCenter, 0f, 0.05f)) : Vector3.zero;

        static readonly Color HandleCold = new Color(0.62f, 0.64f, 0.68f);
        static readonly Color HandleHot = new Color(1f, 0.12f, 0.04f);

        /// <param name="door">Door threshold on the floor.</param>
        /// <param name="inward">Horizontal unit vector from the door into the room.</param>
        /// <param name="handle">Door handle point (on the door's plane).</param>
        /// <param name="corridorWindows">Corridor-side window points on the floor (same order as the drill layout).</param>
        /// <param name="corridorBottoms">Measured lower edge of each corridor window, or a negative value when unknown.</param>
        /// <param name="farPoint">A floor point on the far side of the room (used to size the smoke layer).</param>
        public static BlockedExitStage Build(Transform parent, DrillVisualKit kit, DrillTuning tuning, Vector3 door, Vector3 inward, Vector3 handle,
            IList<Vector3> corridorWindows, IList<float> corridorBottoms, Vector3 farPoint, float standingHeight)
        {
            var s = new BlockedExitStage();
            var root = new GameObject("BlockedExitStage").transform;
            root.SetParent(parent, false);
            s.Root = root;
            s.FloorY = door.y;

            inward.y = 0f;
            inward = inward.sqrMagnitude > 0.0001f ? inward.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, inward);
            Quaternion facingRoom = Quaternion.LookRotation(inward, Vector3.up);
            Quaternion facingDoor = Quaternion.LookRotation(-inward, Vector3.up);

            const float doorWidth = 0.9f;
            const float doorHeight = 2.1f;

            Material red = MaterialUtil.CreateLit(new Color(0.9f, 0.1f, 0.08f));
            Material green = kit.Opaque(kit.exitGreenMaterial, new Color(0.1f, 0.7f, 0.3f));
            Material cloth = MaterialUtil.CreateLit(new Color(0.85f, 0.83f, 0.78f));
            Material clothStripe = kit.Opaque(kit.fabricMaterial, new Color(0.12f, 0.35f, 0.75f));
            Material pane = MaterialUtil.CreateTransparentUnlit();
            MaterialUtil.SetColor(pane, new Color(0.55f, 0.65f, 0.75f, 0.45f));

            // ---- Fire in the corridor: right behind the door (seen through the glass door) and along the corridor windows. ----
            s.FirePosition = door - inward * 0.8f;
            s.fireRoot = new GameObject("CorridorFire");
            s.fireRoot.transform.SetParent(root, false);
            var firePoints = new List<Vector3> { s.FirePosition };
            int nearestWindow = -1;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < corridorWindows.Count; i++)
            {
                float d = (corridorWindows[i] - door).sqrMagnitude;
                if (d < nearestDistance && d > 1f)
                {
                    nearestDistance = d;
                    nearestWindow = i;
                }
            }
            if (nearestWindow >= 0)
            {
                Vector3 w = corridorWindows[nearestWindow];
                w.y = door.y;
                firePoints.Add(w - inward * 1.0f);
            }
            else
            {
                firePoints.Add(door - inward * 1.0f + right * 1.5f);
            }
            for (int i = 0; i < firePoints.Count; i++)
            {
                if (kit.largeFlamesPrefab != null)
                {
                    Object.Instantiate(kit.largeFlamesPrefab, firePoints[i], Quaternion.identity, s.fireRoot.transform).name = "LargeFlames" + i;
                }
                else
                {
                    if (kit.firePrefab != null)
                    {
                        var f = Object.Instantiate(kit.firePrefab, firePoints[i], Quaternion.identity, s.fireRoot.transform);
                        f.name = "Flames" + i;
                        f.transform.localScale = Vector3.one * 2f;
                    }
                    ParticleFactory.Flames(s.fireRoot.transform, firePoints[i], kit.FireParticles);
                }
            }
            foreach (var ps in s.fireRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                s.flames.Add(ps);
                s.flameRates.Add(ps.emission.rateOverTimeMultiplier);
            }
            s.fireLight = new GameObject("FireLight").AddComponent<Light>();
            s.fireLight.transform.SetParent(s.fireRoot.transform, false);
            s.fireLight.transform.position = s.FirePosition + Vector3.up * 1.2f + inward * 0.9f;
            s.fireLight.type = LightType.Point;
            s.fireLight.color = new Color(1f, 0.5f, 0.15f);
            s.fireLight.range = 6f;
            s.fireLight.intensity = 3f;
            s.fireRoot.SetActive(false);

            // ---- Hot door: glowing edges and a faint orange panel over the door. ----
            s.heatMaterial = MaterialUtil.CreateTransparentUnlit();
            MaterialUtil.SetColor(s.heatMaterial, new Color(1f, 0.35f, 0.05f, 0.6f));
            s.heatPanelMaterial = MaterialUtil.CreateTransparentUnlit();
            MaterialUtil.SetColor(s.heatPanelMaterial, new Color(1f, 0.3f, 0.05f, 0.05f));
            s.doorHeat = new GameObject("DoorHeat");
            s.doorHeat.transform.SetParent(root, false);
            Vector3 face = door + inward * 0.03f;
            AddBox(s.doorHeat.transform, "EdgeL", face - right * (doorWidth * 0.5f) + Vector3.up * (doorHeight * 0.5f), facingRoom, new Vector3(0.015f, doorHeight, 0.005f), s.heatMaterial);
            AddBox(s.doorHeat.transform, "EdgeR", face + right * (doorWidth * 0.5f) + Vector3.up * (doorHeight * 0.5f), facingRoom, new Vector3(0.015f, doorHeight, 0.005f), s.heatMaterial);
            AddBox(s.doorHeat.transform, "EdgeTop", face + Vector3.up * doorHeight, facingRoom, new Vector3(doorWidth, 0.015f, 0.005f), s.heatMaterial);
            AddBox(s.doorHeat.transform, "Gap", face + Vector3.up * 0.015f, facingRoom, new Vector3(doorWidth, 0.015f, 0.005f), s.heatMaterial);
            var panel = Shapes.Primitive(PrimitiveType.Quad, s.doorHeat.transform, "HeatPanel", Vector3.zero, Quaternion.identity, new Vector3(doorWidth, doorHeight, 1f), s.heatPanelMaterial);
            panel.transform.SetPositionAndRotation(face + Vector3.up * (doorHeight * 0.5f), facingDoor);
            s.doorHeat.SetActive(false);

            // ---- Door handle: grey, then red-hot with a pulsing halo once the fire is revealed. ----
            Vector3 handlePos = handle + inward * 0.04f;
            s.handleMaterial = MaterialUtil.CreateLit(HandleCold);
            var handleRoot = new GameObject("DoorHandle").transform;
            handleRoot.SetParent(root, false);
            handleRoot.SetPositionAndRotation(handlePos, facingRoom);
            float towardCenter = Vector3.Dot(door - handle, right) >= 0f ? 1f : -1f;
            s.handleRoot = handleRoot;
            s.handleTowardCenter = towardCenter;
            s.doorInward = inward;
            Shapes.Primitive(PrimitiveType.Cylinder, handleRoot, "Rosette", new Vector3(0f, 0f, -0.01f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.06f, 0.01f, 0.06f), s.handleMaterial);
            // The lever turns about the handle's axis (local Z, out of the door) when the learner drags it down.
            s.leverPivot = new GameObject("LeverPivot").transform;
            s.leverPivot.SetParent(handleRoot, false);
            Shapes.Box(s.leverPivot, "Neck", new Vector3(0f, 0f, 0.025f), new Vector3(0.02f, 0.02f, 0.05f), s.handleMaterial);
            Shapes.Box(s.leverPivot, "Lever", new Vector3(0.06f * towardCenter, 0f, 0.05f), new Vector3(0.14f, 0.022f, 0.022f), s.handleMaterial);
            s.BuildHands(kit);
            s.handleHaloMaterial = kit.MakeSmokeLayer(new Color(1f, 0.2f, 0.05f, 0.4f));
            s.handleHalo = Shapes.Primitive(PrimitiveType.Quad, handleRoot, "HeatGlow", new Vector3(0.04f * towardCenter, 0f, 0.07f), Quaternion.Euler(0f, 180f, 0f), new Vector3(0.22f, 0.12f, 1f), s.handleHaloMaterial).transform;
            s.handleHalo.gameObject.SetActive(false);

            // ---- Smoke seeping under the door until it is sealed. ----
            if (kit.smokePrefab != null)
            {
                var leak = Object.Instantiate(kit.smokePrefab, door + Vector3.up * 0.05f + inward * 0.15f, facingRoom, root);
                leak.name = "DoorGapSmoke";
                leak.transform.localScale = Vector3.one * 0.5f;
                foreach (var ps in leak.GetComponentsInChildren<ParticleSystem>(true))
                {
                    s.doorSmoke.Add(ps);
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            // ---- Rolled towel pressed against the gap (grows in while the learner holds "seal"). ----
            s.towelLength = doorWidth;
            s.towel = new GameObject("Towel").transform;
            s.towel.SetParent(root, false);
            s.towel.SetPositionAndRotation(door + Vector3.up * 0.06f + inward * 0.11f, facingRoom);
            Quaternion lying = Quaternion.Euler(0f, 0f, 90f);
            Shapes.Primitive(PrimitiveType.Cylinder, s.towel, "Roll", Vector3.zero, lying, new Vector3(0.12f, doorWidth * 0.5f, 0.12f), cloth);
            Shapes.Primitive(PrimitiveType.Cylinder, s.towel, "StripeA", new Vector3(-doorWidth * 0.3f, 0f, 0f), lying, new Vector3(0.125f, 0.03f, 0.125f), clothStripe);
            Shapes.Primitive(PrimitiveType.Cylinder, s.towel, "StripeB", new Vector3(doorWidth * 0.3f, 0f, 0f), lying, new Vector3(0.125f, 0.03f, 0.125f), clothStripe);
            s.towel.gameObject.SetActive(false);

            // ---- EXIT sign above the door (the project's sign model), crossed out with a slim red X once the fire is revealed. ----
            s.exitCross = new GameObject("ExitBlocked");
            s.exitCross.transform.SetParent(root, false);
            Vector3 signCenter;
            float signWidth;
            if (kit.exitSignPrefab != null)
            {
                // Same mounting as door B in scenario 3 (classroom_fire): the prefab holds its sign about 1.6 m above its pivot.
                var sign = Object.Instantiate(kit.exitSignPrefab, root);
                sign.name = "ExitSign";
                sign.transform.SetPositionAndRotation(door + Vector3.up * 0.62f + inward * 0.08f, facingDoor);
                Bounds b = new Bounds(door + Vector3.up * (doorHeight + 0.15f) + inward * 0.08f, Vector3.zero);
                bool any = false;
                foreach (var r in sign.GetComponentsInChildren<Renderer>())
                {
                    if (!any) b = r.bounds;
                    else b.Encapsulate(r.bounds);
                    any = true;
                }
                signCenter = b.center + inward * (Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(inward.x), 0f, Mathf.Abs(inward.z)))) + 0.015f);
                signWidth = Mathf.Clamp(2f * Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(right.x), 0f, Mathf.Abs(right.z)))), 0.25f, 0.8f);
            }
            else
            {
                Vector3 signPos = door + Vector3.up * (doorHeight + 0.15f) + inward * 0.06f;
                AddBox(root, "ExitSign", signPos, facingRoom, new Vector3(0.4f, 0.15f, 0.03f), green);
                Shapes.Label(root, "EXIT", signPos + inward * 0.02f, facingDoor, 0.014f, Color.white, kit.Font);
                signCenter = signPos + inward * 0.03f;
                signWidth = 0.4f;
            }
            float barLength = signWidth * 0.75f;
            AddBox(s.exitCross.transform, "Bar1", signCenter, facingRoom * Quaternion.Euler(0f, 0f, 22f), new Vector3(barLength, 0.02f, 0.005f), red);
            AddBox(s.exitCross.transform, "Bar2", signCenter, facingRoom * Quaternion.Euler(0f, 0f, -22f), new Vector3(barLength, 0.02f, 0.005f), red);
            s.exitCross.SetActive(false);

            // ---- Corridor windows: a grey pane appears when the learner closes one. ----
            for (int i = 0; i < corridorWindows.Count; i++)
            {
                float bottom = corridorBottoms != null && i < corridorBottoms.Count && corridorBottoms[i] >= 0f ? corridorBottoms[i] : 1.0f;
                Vector3 c = corridorWindows[i] + Vector3.up * (bottom + 0.45f) + inward * 0.03f;
                var p = AddBox(root, "ClosedPane" + i, c, facingRoom, new Vector3(1.2f, 0.9f, 0.02f), pane);
                p.SetActive(false);
                s.corridorPanes.Add(p);
            }

            // ---- Smoke layer over the room, entering at the door. ----
            Vector3 far = farPoint;
            far.y = door.y;
            if ((far - door).sqrMagnitude < 1f) far = door + inward * 5f;
            var frame = RoomFrame.Create(door, far, standingHeight, tuning);
            s.smoke = SmokeVisual.Create(root, frame, door + inward * 0.3f, kit);
            s.smoke.gameObject.SetActive(false);

            // ---- Guide beacon: a small floor ring and a bobbing gem over the target (hidden once the learner is close). ----
            s.beacon = new GameObject("GuideBeacon").transform;
            s.beacon.SetParent(root, false);
            s.beaconRingMaterial = kit.MakeZone(new Color(0.3f, 1f, 0.45f, 0.7f));
            var ring = Shapes.FloorDisc(s.beacon, "Ring", s.beaconRingMaterial, 0.015f);
            ring.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            s.beaconGemMaterial = MaterialUtil.CreateTransparentUnlit();
            s.beaconGem = Shapes.Primitive(PrimitiveType.Cube, s.beacon, "Gem", new Vector3(0f, 1.3f, 0f), Quaternion.Euler(45f, 0f, 45f), Vector3.one * 0.09f, s.beaconGemMaterial).transform;
            s.beacon.gameObject.SetActive(false);

            return s;
        }

        static GameObject AddBox(Transform parent, string name, Vector3 worldPos, Quaternion worldRot, Vector3 size, Material m)
        {
            var go = Shapes.Box(parent, name, Vector3.zero, size, m);
            go.transform.SetPositionAndRotation(worldPos, worldRot);
            return go;
        }

        static Color BeaconColor(GuideKind kind)
        {
            switch (kind)
            {
                case GuideKind.Door: return new Color(0.3f, 1f, 0.45f);
                case GuideKind.CorridorWindow: return new Color(1f, 0.78f, 0.2f);
                default: return new Color(0.35f, 0.7f, 1f);
            }
        }

        /// <summary>Matches the visuals to the drill state; call every frame during the drill.</summary>
        public void Sync(BlockedExitDrill drill, Vector3 camera, float time)
        {
            bool revealed = drill.Revealed;
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);

            if (fireRoot.activeSelf != revealed) fireRoot.SetActive(revealed);
            if (revealed) fireLight.intensity = 2.6f + 0.7f * Mathf.Sin(time * 9f) + 0.3f * Mathf.Sin(time * 23f);

            if (smoke.gameObject.activeSelf != revealed) smoke.gameObject.SetActive(revealed);
            if (revealed) smoke.SetHeight(FloorY + drill.SmokeHeight);

            if (doorHeat.activeSelf != revealed) doorHeat.SetActive(revealed);
            if (revealed)
            {
                MaterialUtil.SetColor(heatMaterial, new Color(1f, 0.3f + 0.15f * pulse, 0.05f, 0.55f + 0.4f * pulse));
                MaterialUtil.SetColor(heatPanelMaterial, new Color(1f, 0.3f, 0.05f, drill.DoorSealed ? 0.06f : 0.08f + 0.08f * pulse));
            }

            // Handle: red-hot once revealed, brightest while the learner tests the door.
            bool testing = drill.Holding == BlockedExitAction.TestDoor;
            bool hot = revealed || testing;
            if (handleHalo.gameObject.activeSelf != hot) handleHalo.gameObject.SetActive(hot);
            float heat = hot ? (testing ? 0.7f + 0.3f * pulse : 0.45f + 0.35f * pulse) : 0f;
            MaterialUtil.SetColor(handleMaterial, Color.Lerp(HandleCold, HandleHot, heat));
            if (hot)
            {
                MaterialUtil.SetColor(handleHaloMaterial, new Color(1f, 0.2f, 0.05f, 0.2f + 0.4f * heat));
                float glow = 0.9f + 0.2f * pulse;
                handleHalo.localScale = new Vector3(0.22f * glow, 0.12f * glow, 1f);
            }

            // Smoke under the door: on while revealed and not sealed.
            bool leak = revealed && !drill.DoorSealed && !drill.Finished;
            if (leak != doorSmokeOn)
            {
                doorSmokeOn = leak;
                foreach (var ps in doorSmoke)
                {
                    if (leak) ps.Play(true);
                    else ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            // Towel: grows along the gap while "seal" is held, stays once sealed.
            bool sealing = drill.Holding == BlockedExitAction.SealDoor;
            bool showTowel = drill.DoorSealed || sealing;
            if (towel.gameObject.activeSelf != showTowel) towel.gameObject.SetActive(showTowel);
            if (showTowel)
            {
                float k = drill.DoorSealed ? 1f : Mathf.Max(0.05f, drill.HoldProgress);
                towel.localScale = new Vector3(k, 1f, 1f);
            }

            // The red X over EXIT confused testers (21/12): the sign stays plain; the hot door tells the story.
            if (exitCross.activeSelf) exitCross.SetActive(false);
            for (int i = 0; i < corridorPanes.Count; i++)
            {
                bool closed = !drill.IsCorridorWindowOpen(i);
                if (corridorPanes[i].activeSelf != closed) corridorPanes[i].SetActive(closed);
            }

            // Beacon over the guide target, hidden when the learner is already close to it.
            FloorPoint t = drill.GuideTarget;
            float dx = t.X - camera.x;
            float dz = t.Z - camera.z;
            bool showBeacon = !drill.Finished && dx * dx + dz * dz > 1.3f * 1.3f;
            if (beacon.gameObject.activeSelf != showBeacon) beacon.gameObject.SetActive(showBeacon);
            if (showBeacon)
            {
                beacon.position = new Vector3(t.X, FloorY, t.Z);
                GuideKind kind = drill.GuideTargetKind;
                Color c = BeaconColor(kind);
                if (kind != beaconKind)
                {
                    beaconKind = kind;
                    MaterialUtil.SetColor(beaconRingMaterial, new Color(c.r, c.g, c.b, 0.7f));
                }
                MaterialUtil.SetColor(beaconGemMaterial, new Color(c.r, c.g, c.b, 0.85f));
                beaconGem.localPosition = new Vector3(0f, 1.3f + 0.06f * Mathf.Sin(time * 3f), 0f);
                beaconGem.localRotation = Quaternion.Euler(45f, time * 90f, 45f);
            }
        }

        /// <summary>
        /// Virtual hand at the door: the back of the hand pressed on the door beside the handle (testing the heat),
        /// or a hand gripping the lever and turning it down by <paramref name="turn01"/> (0 = rest, 1 = fully turned).
        /// </summary>
        public void SetHand(HandPose pose, float turn01, float dt)
        {
            if (handleRoot == null) return;
            float angle = -45f * handleTowardCenter * Mathf.Clamp01(turn01);
            leverPivot.localRotation = Quaternion.Euler(0f, 0f, angle);

            bool flat = pose == HandPose.BackOfHand;
            flatPress = flat ? Mathf.MoveTowards(flatPress, 1f, dt * 5f) : 0f;
            if (flatHand != null)
            {
                if (flatHand.gameObject.activeSelf != flat) flatHand.gameObject.SetActive(flat);
                if (flat)
                {
                    // Slides in from 6 cm in front of the door and rests on it, above the handle and towards the door's middle.
                    Vector3 onDoor = handleRoot.TransformPoint(new Vector3(0.05f * handleTowardCenter, 0.13f, -0.035f));
                    flatHand.position = onDoor + doorInward * (0.06f * (1f - flatPress));
                }
            }
            bool grip = pose == HandPose.Grip;
            if (gripHand != null && gripHand.gameObject.activeSelf != grip) gripHand.gameObject.SetActive(grip);
        }

        /// <summary>The two hand poses from the kit's VirtualHand model, or simple stand-ins when it is missing.</summary>
        void BuildHands(DrillVisualKit kit)
        {
            Transform flatSource = null;
            Transform gripSource = null;
            if (kit.handPrefab != null)
            {
                var model = Object.Instantiate(kit.handPrefab, Root);
                model.name = "VirtualHand";
                flatSource = FindDeep(model.transform, "HandFlat");
                gripSource = FindDeep(model.transform, "HandGrip");
                if (flatSource != null) flatSource.SetParent(Root, false);
                if (gripSource != null) gripSource.SetParent(Root, false);
                Object.Destroy(model);
            }
            Material skin = MaterialUtil.CreateLit(new Color(0.86f, 0.64f, 0.52f));
            if (flatSource == null)
            {
                flatSource = new GameObject("HandFlat").transform;
                flatSource.SetParent(Root, false);
                Shapes.Box(flatSource, "Palm", new Vector3(0f, 0f, -0.012f), new Vector3(0.085f, 0.1f, 0.022f), skin);
                for (int i = 0; i < 4; i++)
                {
                    Shapes.Box(flatSource, "Finger" + i, new Vector3(-0.03f + 0.02f * i, 0.09f, -0.012f), new Vector3(0.017f, 0.075f, 0.018f), skin);
                }
            }
            if (gripSource == null)
            {
                gripSource = new GameObject("HandGrip").transform;
                gripSource.SetParent(Root, false);
                Shapes.Box(gripSource, "Fist", new Vector3(0f, 0.005f, 0.02f), new Vector3(0.085f, 0.05f, 0.05f), skin);
            }

            // Back of the hand on the door, palm and fingers towards the room. The model's palm side is where its
            // mesh lies relative to its origin (the origin sits on the back of the palm), whatever the importer's handedness.
            flatHand = new GameObject("BackOfHand").transform;
            flatHand.SetParent(Root, false);
            flatHand.rotation = Quaternion.LookRotation(doorInward, Vector3.up);
            flatSource.SetParent(flatHand, false);
            flatSource.localPosition = Vector3.zero;
            flatSource.localRotation = MeshSide(flatSource) < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            flatHand.gameObject.SetActive(false);

            // Fist around the lever, forearm towards the room; follows the lever as it turns.
            gripHand = new GameObject("GripHand").transform;
            gripHand.SetParent(leverPivot, false);
            gripHand.localPosition = new Vector3(0.07f * handleTowardCenter, 0f, 0.05f);
            gripHand.localRotation = Quaternion.identity;
            gripSource.SetParent(gripHand, false);
            gripSource.localPosition = Vector3.zero;
            gripSource.localRotation = MeshSide(gripSource) < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            gripHand.gameObject.SetActive(false);
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform found = FindDeep(t.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>Sign of the mesh's centre along the object's local Z (which side of its origin the hand lies on).</summary>
        static float MeshSide(Transform t)
        {
            var mf = t.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return 1f;
            Vector3 c = t.InverseTransformPoint(mf.transform.TransformPoint(mf.sharedMesh.bounds.center));
            return c.z >= 0f ? 1f : -1f;
        }

        public void SetEmissionScale(float scale)
        {
            for (int i = 0; i < flames.Count; i++)
            {
                if (flames[i] == null) continue;
                var e = flames[i].emission;
                e.rateOverTimeMultiplier = flameRates[i] * scale;
            }
            if (smoke != null) smoke.SetEmissionScale(scale);
        }

        public void Destroy()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
            Root = null;
        }
    }
}
