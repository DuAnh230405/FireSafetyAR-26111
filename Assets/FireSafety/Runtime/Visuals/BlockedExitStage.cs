using System.Collections.Generic;
using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// AR visuals of the "only exit blocked" scenario, placed from the openings the learner marked:
    /// fire and orange light in the corridor behind the door, a hot glow around the door, a towel once sealed,
    /// a crossed-out EXIT sign, glass panes on corridor windows once closed, the smoke layer and the floor guide line.
    /// </summary>
    public sealed class BlockedExitStage
    {
        public Transform Root { get; private set; }
        public float FloorY { get; private set; }
        public Vector3 FirePosition { get; private set; }

        FireVisual fire;
        Light fireLight;
        SmokeVisual smoke;
        GameObject doorGlow;
        GameObject towel;
        GameObject exitCross;
        LineRenderer guide;
        readonly List<GameObject> corridorPanes = new List<GameObject>();

        /// <param name="door">Door threshold on the floor.</param>
        /// <param name="inward">Horizontal unit vector from the door into the room.</param>
        /// <param name="corridorWindows">Corridor-side window points on the floor (same order as the drill layout).</param>
        /// <param name="corridorBottoms">Measured lower edge of each corridor window, or a negative value when unknown.</param>
        /// <param name="farPoint">A floor point on the far side of the room (used to size the smoke layer).</param>
        public static BlockedExitStage Build(Transform parent, DrillVisualKit kit, DrillTuning tuning, Vector3 door, Vector3 inward,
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

            Material glow = MaterialUtil.CreateLit(new Color(1f, 0.45f, 0.08f));
            Material red = MaterialUtil.CreateLit(new Color(0.9f, 0.1f, 0.08f));
            Material green = kit.Opaque(kit.exitGreenMaterial, new Color(0.1f, 0.7f, 0.3f));
            Material cloth = kit.Opaque(kit.fabricMaterial, new Color(0.12f, 0.35f, 0.75f));
            Material pane = MaterialUtil.CreateTransparentUnlit();
            MaterialUtil.SetColor(pane, new Color(0.55f, 0.65f, 0.75f, 0.45f));

            const float doorWidth = 0.9f;
            const float doorHeight = 2.1f;

            // Hot door: glowing posts and gap, shown once the fire is revealed.
            s.doorGlow = new GameObject("DoorHotGlow");
            s.doorGlow.transform.SetParent(root, false);
            AddBox(s.doorGlow.transform, "PostL", door - right * (doorWidth * 0.5f) + Vector3.up * (doorHeight * 0.5f) + inward * 0.04f, facingRoom, new Vector3(0.05f, doorHeight, 0.03f), glow);
            AddBox(s.doorGlow.transform, "PostR", door + right * (doorWidth * 0.5f) + Vector3.up * (doorHeight * 0.5f) + inward * 0.04f, facingRoom, new Vector3(0.05f, doorHeight, 0.03f), glow);
            AddBox(s.doorGlow.transform, "Gap", door + Vector3.up * 0.02f + inward * 0.04f, facingRoom, new Vector3(doorWidth, 0.03f, 0.03f), glow);

            s.towel = AddBox(root, "Towel", door + Vector3.up * 0.05f + inward * 0.12f, facingRoom, new Vector3(doorWidth, 0.1f, 0.16f), cloth);

            // EXIT sign above the door, crossed out when the fire is revealed.
            Vector3 signPos = door + Vector3.up * (doorHeight + 0.25f) + inward * 0.06f;
            AddBox(root, "ExitSign", signPos, facingRoom, new Vector3(0.6f, 0.22f, 0.03f), green);
            Shapes.Label(root, "EXIT", signPos + inward * 0.02f, Quaternion.LookRotation(-inward, Vector3.up), 0.03f, Color.white, kit.Font);
            s.exitCross = new GameObject("ExitBlocked");
            s.exitCross.transform.SetParent(root, false);
            AddBox(s.exitCross.transform, "Bar1", signPos + inward * 0.03f, facingRoom * Quaternion.Euler(0f, 0f, 20f), new Vector3(0.7f, 0.04f, 0.01f), red);
            AddBox(s.exitCross.transform, "Bar2", signPos + inward * 0.03f, facingRoom * Quaternion.Euler(0f, 0f, -20f), new Vector3(0.7f, 0.04f, 0.01f), red);

            // Fire in the corridor just behind the door, with an orange light.
            s.FirePosition = door - inward * 1.2f + right * 0.6f;
            s.fire = FireVisual.Create(root, s.FirePosition, kit);
            s.fire.SetRadius(0.8f);
            s.fireLight = new GameObject("FireLight").AddComponent<Light>();
            s.fireLight.transform.SetParent(root, false);
            s.fireLight.transform.position = s.FirePosition + Vector3.up * 1.2f + inward * 0.6f;
            s.fireLight.type = LightType.Point;
            s.fireLight.color = new Color(1f, 0.5f, 0.15f);
            s.fireLight.range = 6f;
            s.fireLight.intensity = 3f;

            // Corridor windows: a grey pane appears when the learner closes one.
            for (int i = 0; i < corridorWindows.Count; i++)
            {
                float bottom = corridorBottoms != null && i < corridorBottoms.Count && corridorBottoms[i] >= 0f ? corridorBottoms[i] : 1.3f;
                Vector3 c = corridorWindows[i] + Vector3.up * (bottom + 0.45f) + inward * 0.03f;
                s.corridorPanes.Add(AddBox(root, "ClosedPane" + i, c, facingRoom, new Vector3(1.2f, 0.9f, 0.02f), pane));
            }

            // Smoke layer over the room, entering at the door.
            Vector3 far = farPoint;
            far.y = door.y;
            if ((far - door).sqrMagnitude < 1f) far = door + inward * 5f;
            var frame = RoomFrame.Create(door, far, standingHeight, tuning);
            s.smoke = SmokeVisual.Create(root, frame, door + inward * 0.3f, kit);

            // Guide line on the floor.
            var guideGo = new GameObject("GuideLine");
            guideGo.transform.SetParent(root, false);
            s.guide = guideGo.AddComponent<LineRenderer>();
            s.guide.positionCount = 2;
            s.guide.startWidth = 0.06f;
            s.guide.endWidth = 0.06f;
            s.guide.useWorldSpace = true;
            Shader lineShader = Shader.Find("Sprites/Default");
            s.guide.sharedMaterial = lineShader != null ? new Material(lineShader) : MaterialUtil.CreateTransparentUnlit();
            s.guide.startColor = new Color(0.2f, 0.65f, 1f, 0.9f);
            s.guide.endColor = new Color(0.2f, 0.65f, 1f, 0.9f);
            s.guide.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            return s;
        }

        static GameObject AddBox(Transform parent, string name, Vector3 worldPos, Quaternion worldRot, Vector3 size, Material m)
        {
            var go = Shapes.Box(parent, name, Vector3.zero, size, m);
            go.transform.SetPositionAndRotation(worldPos, worldRot);
            return go;
        }

        /// <summary>Matches the visuals to the drill state; call every frame during the drill.</summary>
        public void Sync(BlockedExitDrill drill, Vector3 camera, bool showGuide, float time)
        {
            bool revealed = drill.Revealed;
            smoke.gameObject.SetActive(revealed);
            if (revealed) smoke.SetHeight(FloorY + drill.SmokeHeight);
            fire.gameObject.SetActive(revealed);
            fireLight.enabled = revealed;
            fireLight.intensity = 2.6f + 0.6f * Mathf.Sin(time * 9f) + 0.3f * Mathf.Sin(time * 23f);
            doorGlow.SetActive(revealed);
            exitCross.SetActive(revealed);
            towel.SetActive(drill.DoorSealed);
            for (int i = 0; i < corridorPanes.Count; i++) corridorPanes[i].SetActive(!drill.IsCorridorWindowOpen(i));

            guide.enabled = showGuide && !drill.Finished;
            FloorPoint t = drill.GuideTarget;
            guide.SetPosition(0, new Vector3(camera.x, FloorY + 0.03f, camera.z));
            guide.SetPosition(1, new Vector3(t.X, FloorY + 0.03f, t.Z));
        }

        public void SetEmissionScale(float scale)
        {
            if (fire != null) fire.SetEmissionScale(scale);
            if (smoke != null) smoke.SetEmissionScale(scale);
        }

        public void Destroy()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
            Root = null;
        }
    }
}
