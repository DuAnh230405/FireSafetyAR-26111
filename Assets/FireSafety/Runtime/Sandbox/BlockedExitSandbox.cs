using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace FireSafety
{
    /// <summary>
    /// Editor test bench for the "only exit blocked" scenario: builds the 4th-floor exam room from
    /// scenario_data.json (blocked_exit) and lets you play the drill with keyboard and mouse, no phone needed.
    /// The camera stands for the phone: WASD walks, right mouse drag looks, C crouches, Q/E lower/raise the phone.
    /// Made by Fire Safety > Blocked Exit > Build Editor Sandbox Scene. Not part of the AR app flow.
    /// </summary>
    public sealed class BlockedExitSandbox : MonoBehaviour
    {
        const string ScenarioId = "blocked_exit";
        const float WallHeight = 3.0f;
        const float WallThickness = 0.12f;
        const float ObstacleMargin = 0.2f;
        const float FloorToParkingLot = 12f;

        public TextAsset scenarioJson;
        public DrillVisualKit kit;
        public float standingHeight = 1.3f;
        public float crouchHeight = 0.7f;
        public float walkSpeed = 1.2f;
        public float lookSensitivity = 0.15f;
        public Vector2 startPosition = new Vector2(6.5f, 3.25f);

        ScenarioDatabase db;
        ScenarioDefinition scenario;
        BlockedExitTuning rules;
        BlockedExitDrill drill;

        Camera cam;
        Transform room;
        LineRenderer guide;
        bool showGuide = true;

        Vector2 pos;
        float yaw = -90f;
        float pitch = 8f;
        float phoneHeight;

        readonly List<Rect> obstacles = new List<Rect>();
        readonly List<ScenarioItem> corridorItems = new List<ScenarioItem>();
        readonly List<ScenarioItem> outsideItems = new List<ScenarioItem>();
        readonly List<GameObject> corridorGlass = new List<GameObject>();
        ScenarioItem doorItem;

        SmokeVisual smoke;
        FireVisual fire;
        Light fireLight;
        GameObject doorGlow;
        GameObject towel;
        GameObject exitCross;
        Light signalLight;
        Light rescueRed;
        Light rescueBlue;

        string banner = "";
        Color bannerColor = Color.white;
        float bannerUntil;
        bool dialOpen;
        string dialBuffer = "";

        GUIStyle textStyle;
        GUIStyle bigStyle;
        GUIStyle bannerStyle;

        void Start()
        {
            if (kit == null) kit = GetComponent<DrillVisualKit>();
            if (kit == null) kit = gameObject.AddComponent<DrillVisualKit>();
            if (scenarioJson == null)
            {
                Debug.LogError("[FireSafety] BlockedExitSandbox: assign scenario_data.json.");
                enabled = false;
                return;
            }
            db = ScenarioDatabase.FromJson(scenarioJson.text);
            scenario = db.Find(ScenarioId);
            if (scenario == null)
            {
                Debug.LogError("[FireSafety] BlockedExitSandbox: scenario '" + ScenarioId + "' not found in scenario_data.json.");
                enabled = false;
                return;
            }
            rules = scenario.blockedExit ?? new BlockedExitTuning();

            var camGo = new GameObject("SandboxCamera (phone)");
            cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 65f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.74f, 0.86f);
            camGo.AddComponent<AudioListener>();

            Restart();
        }

        // ---------------- Setup ----------------

        void Restart()
        {
            if (room != null) Destroy(room.gameObject);
            room = new GameObject("ExamRoom").transform;
            room.SetParent(transform, false);

            obstacles.Clear();
            corridorItems.Clear();
            outsideItems.Clear();
            corridorGlass.Clear();
            doorItem = null;

            CollectOpenings();
            BuildRoom();

            pos = startPosition;
            phoneHeight = standingHeight;
            yaw = -90f;
            pitch = 8f;
            dialOpen = false;
            dialBuffer = "";

            drill = new BlockedExitDrill(db.tuning, rules, BuildLayout(), standingHeight, new FloorPoint(pos.x, pos.y));
            drill.Changed += OnDrillEvent;
            ShowBanner(VNBlockedExit.Alarm, new Color(1f, 0.35f, 0.3f), 5f);
            SyncVisuals();
            PlaceCamera();
        }

        void CollectOpenings()
        {
            foreach (var item in scenario.items)
            {
                if (item == null) continue;
                if (item.kind == ItemKind.MainDoor && doorItem == null) doorItem = item;
                else if (item.kind == ItemKind.CorridorWindow) corridorItems.Add(item);
                else if (item.kind == ItemKind.OutsideWindow) outsideItems.Add(item);
            }
            if (doorItem == null) Debug.LogError("[FireSafety] blocked_exit needs one MainDoor item.");

            // Check the data against the same rule the AR app will use on tapped openings.
            foreach (var item in scenario.items)
            {
                if (item == null || doorItem == null) continue;
                if (item.kind != ItemKind.MainDoor && item.kind != ItemKind.CorridorWindow && item.kind != ItemKind.OutsideWindow) continue;
                bool sameWall = Mathf.Abs(item.z - doorItem.z) < 0.01f;
                OpeningType type = OpeningClassifier.Classify(item.bottom, item.height, sameWall, rules);
                Debug.Log("[FireSafety] " + item.id + ": bottom " + item.bottom.ToString("0.00") + " m, height " + item.height.ToString("0.00") + " m -> " + type);
            }
        }

        /// <summary>Inward direction of the wall an opening sits on (+1: wall at z = 0, -1: far wall).</summary>
        float Inward(ScenarioItem item)
        {
            return item.z < scenario.roomDepth * 0.5f ? 1f : -1f;
        }

        FloorPoint StandPoint(ScenarioItem item)
        {
            return new FloorPoint(item.x, item.z + Inward(item) * rules.standOffWall);
        }

        BlockedExitLayout BuildLayout()
        {
            var layout = new BlockedExitLayout
            {
                Door = doorItem != null ? StandPoint(doorItem) : new FloorPoint(0f, 0f),
                CorridorWindows = new FloorPoint[corridorItems.Count],
                OutsideWindows = new FloorPoint[outsideItems.Count]
            };
            for (int i = 0; i < corridorItems.Count; i++) layout.CorridorWindows[i] = StandPoint(corridorItems[i]);
            for (int i = 0; i < outsideItems.Count; i++) layout.OutsideWindows[i] = StandPoint(outsideItems[i]);
            return layout;
        }

        void BuildRoom()
        {
            float w = scenario.roomWidth;
            float d = scenario.roomDepth;

            Material wall = kit.Opaque(null, new Color(0.87f, 0.85f, 0.8f));
            Material floor = kit.Opaque(null, new Color(0.58f, 0.58f, 0.56f));
            Material corridorFloor = kit.Opaque(null, new Color(0.45f, 0.44f, 0.42f));
            Material asphalt = kit.Opaque(null, new Color(0.25f, 0.26f, 0.28f));
            Material board = kit.Opaque(null, new Color(0.12f, 0.3f, 0.2f));
            Material wood = kit.Opaque(kit.woodMaterial, new Color(0.62f, 0.45f, 0.28f));
            Material door = kit.Opaque(kit.doorMaterial, new Color(0.45f, 0.28f, 0.16f));
            Material green = kit.Opaque(kit.exitGreenMaterial, new Color(0.1f, 0.7f, 0.3f));
            Material red = MaterialUtil.CreateLit(new Color(0.9f, 0.1f, 0.08f));
            Material glow = MaterialUtil.CreateLit(new Color(1f, 0.45f, 0.08f));
            Material cloth = kit.Opaque(kit.fabricMaterial, new Color(0.12f, 0.35f, 0.75f));
            Material glass = MaterialUtil.CreateTransparentUnlit();
            MaterialUtil.SetColor(glass, new Color(0.6f, 0.75f, 0.85f, 0.18f));
            Material closedGlass = MaterialUtil.CreateTransparentUnlit();
            MaterialUtil.SetColor(closedGlass, new Color(0.55f, 0.65f, 0.75f, 0.45f));

            // Floors: classroom, corridor, and the parking lot four floors below.
            Shapes.Box(room, "Floor", new Vector3(w * 0.5f, -0.05f, d * 0.5f), new Vector3(w, 0.1f, d), floor);
            Shapes.Box(room, "CorridorFloor", new Vector3(w * 0.5f, -0.05f, -1.3f), new Vector3(w + 4f, 0.1f, 2.6f), corridorFloor);
            Shapes.Box(room, "CorridorFarWall", new Vector3(w * 0.5f, WallHeight * 0.5f, -2.65f), new Vector3(w + 4f, WallHeight, WallThickness), wall);
            Shapes.Box(room, "ParkingLot", new Vector3(w * 0.5f, -FloorToParkingLot, d + 10f), new Vector3(40f, 0.1f, 20f), asphalt);
            for (int i = 0; i < 6; i++)
            {
                var carColor = MaterialUtil.CreateLit(Color.HSVToRGB(i * 0.16f, 0.55f, 0.8f));
                Shapes.Box(room, "Car" + i, new Vector3(-2f + i * 2.6f, -FloorToParkingLot + 0.75f, d + 6f + (i % 2) * 5f), new Vector3(1.8f, 1.4f, 4.2f), carColor);
            }

            // Side walls and the board on the front wall (x = 0).
            Shapes.Box(room, "FrontWall", new Vector3(-WallThickness * 0.5f, WallHeight * 0.5f, d * 0.5f), new Vector3(WallThickness, WallHeight, d + WallThickness * 2f), wall);
            Shapes.Box(room, "BackWall", new Vector3(w + WallThickness * 0.5f, WallHeight * 0.5f, d * 0.5f), new Vector3(WallThickness, WallHeight, d + WallThickness * 2f), wall);
            Shapes.Box(room, "Board", new Vector3(0.02f, 1.5f, d * 0.5f), new Vector3(0.03f, 1.2f, 3.2f), board);

            // Corridor wall (door + corridor windows) and the outside wall (parking-lot windows).
            var corridorWall = new List<ScenarioItem>(corridorItems);
            if (doorItem != null) corridorWall.Add(doorItem);
            BuildWall("CorridorWall", 0f, corridorWall, wall);
            BuildWall("OutsideWall", d, outsideItems, wall);

            // Door: closed panel, hot glow (shown when the fire is revealed), towel (shown when sealed), EXIT sign.
            if (doorItem != null)
            {
                float n = Inward(doorItem);
                float x = doorItem.x;
                float z = doorItem.z;
                float dw = doorItem.width;
                float dh = doorItem.height;
                Shapes.Box(room, "DoorPanel", new Vector3(x, dh * 0.5f, z), new Vector3(dw - 0.04f, dh - 0.02f, 0.05f), door);

                doorGlow = new GameObject("DoorHotGlow");
                doorGlow.transform.SetParent(room, false);
                Shapes.Box(doorGlow.transform, "PostL", new Vector3(x - dw * 0.5f, dh * 0.5f, z + n * 0.05f), new Vector3(0.05f, dh, 0.03f), glow);
                Shapes.Box(doorGlow.transform, "PostR", new Vector3(x + dw * 0.5f, dh * 0.5f, z + n * 0.05f), new Vector3(0.05f, dh, 0.03f), glow);
                Shapes.Box(doorGlow.transform, "Gap", new Vector3(x, 0.02f, z + n * 0.05f), new Vector3(dw, 0.03f, 0.03f), glow);

                towel = Shapes.Box(room, "Towel", new Vector3(x, 0.05f, z + n * 0.12f), new Vector3(dw, 0.1f, 0.16f), cloth);

                Quaternion facing = n > 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                Shapes.Box(room, "ExitSign", new Vector3(x, dh + 0.25f, z + n * 0.08f), new Vector3(0.6f, 0.22f, 0.03f), green);
                Shapes.Label(room, "EXIT", new Vector3(x, dh + 0.25f, z + n * 0.1f), facing, 0.03f, Color.white, kit.Font);
                exitCross = new GameObject("ExitBlocked");
                exitCross.transform.SetParent(room, false);
                Shapes.Primitive(PrimitiveType.Cube, exitCross.transform, "Bar1", new Vector3(x, dh + 0.25f, z + n * 0.11f), Quaternion.Euler(0f, 0f, 20f), new Vector3(0.7f, 0.04f, 0.01f), red);
                Shapes.Primitive(PrimitiveType.Cube, exitCross.transform, "Bar2", new Vector3(x, dh + 0.25f, z + n * 0.11f), Quaternion.Euler(0f, 0f, -20f), new Vector3(0.7f, 0.04f, 0.01f), red);
            }

            // Corridor windows start open (no glass); glass appears when the learner closes one.
            foreach (var item in corridorItems)
            {
                var g = Shapes.Box(room, "Glass_" + item.id, new Vector3(item.x, item.bottom + item.height * 0.5f, item.z), new Vector3(item.width, item.height, 0.02f), closedGlass);
                corridorGlass.Add(g);
            }
            foreach (var item in outsideItems)
            {
                Shapes.Box(room, "Glass_" + item.id, new Vector3(item.x, item.bottom + item.height * 0.5f, item.z), new Vector3(item.width, item.height, 0.02f), glass);
            }

            // Lectern and desks (obstacles for walking).
            foreach (var item in scenario.items)
            {
                if (item == null) continue;
                if (item.kind == ItemKind.Lectern)
                {
                    Shapes.Box(room, item.id, new Vector3(item.x, item.height * 0.5f, item.z), new Vector3(item.width, item.height, item.depth), wood);
                    obstacles.Add(new Rect(item.x - item.width * 0.5f, item.z - item.depth * 0.5f, item.width, item.depth));
                }
                else if (item.kind == ItemKind.Desk)
                {
                    // Students face the board (-x): the desk is 1 m along z, the chair sits behind it (+x).
                    Props.DeskWithChair(room, item.id, new Vector3(item.x, 0f, item.z), Quaternion.Euler(0f, -90f, 0f), kit);
                    obstacles.Add(new Rect(item.x - 0.3f, item.z - 0.55f, 1.1f, 1.1f));
                }
            }

            // Fire in the corridor, beside the door, with an orange light that shines through the corridor windows.
            Vector3 firePos = doorItem != null ? new Vector3(doorItem.x + 1.2f, 0f, -1.3f) : new Vector3(2f, 0f, -1.3f);
            fire = FireVisual.Create(room, firePos, kit);
            fire.SetRadius(1.0f);
            fireLight = new GameObject("FireLight").AddComponent<Light>();
            fireLight.transform.SetParent(room, false);
            fireLight.transform.position = firePos + new Vector3(0f, 1.3f, 0.4f);
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.5f, 0.15f);
            fireLight.range = 8f;
            fireLight.intensity = 4f;

            // Smoke layer inside the room (shared visual of scenario 3, classroom_fire).
            var frame = RoomFrame.Create(new Vector3(w * 0.5f, 0f, 0f), new Vector3(w * 0.5f, 0f, d), standingHeight, db.tuning);
            Vector3 smokeSource = doorItem != null ? new Vector3(doorItem.x, 0f, doorItem.z + 0.3f) : Vector3.zero;
            smoke = SmokeVisual.Create(room, frame, smokeSource, kit);

            // Signal and rescue lights.
            signalLight = new GameObject("SignalTorch").AddComponent<Light>();
            signalLight.transform.SetParent(room, false);
            signalLight.type = LightType.Spot;
            signalLight.spotAngle = 25f;
            signalLight.range = 30f;
            signalLight.intensity = 6f;
            signalLight.color = new Color(1f, 0.95f, 0.8f);
            rescueRed = MakeRescueLight("RescueRed", new Color(1f, 0.1f, 0.1f), new Vector3(w * 0.35f, -FloorToParkingLot + 3f, d + 4f));
            rescueBlue = MakeRescueLight("RescueBlue", new Color(0.15f, 0.35f, 1f), new Vector3(w * 0.65f, -FloorToParkingLot + 3f, d + 4f));

            // Guide line on the floor.
            var guideGo = new GameObject("GuideLine");
            guideGo.transform.SetParent(room, false);
            guide = guideGo.AddComponent<LineRenderer>();
            guide.positionCount = 2;
            guide.startWidth = 0.06f;
            guide.endWidth = 0.06f;
            guide.useWorldSpace = true;
            Shader lineShader = Shader.Find("Sprites/Default");
            guide.sharedMaterial = new Material(lineShader != null ? lineShader : Shader.Find("Universal Render Pipeline/Unlit"));
            guide.startColor = new Color(0.2f, 0.65f, 1f, 0.9f);
            guide.endColor = new Color(0.2f, 0.65f, 1f, 0.9f);
            guide.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Light MakeRescueLight(string name, Color color, Vector3 position)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(room, false);
            l.transform.position = position;
            l.type = LightType.Point;
            l.color = color;
            l.range = 25f;
            l.intensity = 8f;
            l.enabled = false;
            return l;
        }

        /// <summary>A wall along x at depth z, with holes for the given openings (pieces between, below and above each hole).</summary>
        void BuildWall(string name, float z, List<ScenarioItem> openings, Material m)
        {
            float w = scenario.roomWidth;
            openings.Sort((a, b) => a.x.CompareTo(b.x));
            var parent = new GameObject(name).transform;
            parent.SetParent(room, false);
            float cursor = -WallThickness;
            int piece = 0;
            foreach (var o in openings)
            {
                float left = o.x - o.width * 0.5f;
                float right = o.x + o.width * 0.5f;
                if (left > cursor + 0.001f)
                {
                    Shapes.Box(parent, "Piece" + piece++, new Vector3((cursor + left) * 0.5f, WallHeight * 0.5f, z), new Vector3(left - cursor, WallHeight, WallThickness), m);
                }
                if (o.bottom > 0.01f)
                {
                    Shapes.Box(parent, "Below_" + o.id, new Vector3(o.x, o.bottom * 0.5f, z), new Vector3(o.width, o.bottom, WallThickness), m);
                }
                float top = o.bottom + o.height;
                if (top < WallHeight - 0.01f)
                {
                    Shapes.Box(parent, "Above_" + o.id, new Vector3(o.x, (top + WallHeight) * 0.5f, z), new Vector3(o.width, WallHeight - top, WallThickness), m);
                }
                cursor = Mathf.Max(cursor, right);
            }
            float end = w + WallThickness;
            if (end > cursor + 0.001f)
            {
                Shapes.Box(parent, "Piece" + piece, new Vector3((cursor + end) * 0.5f, WallHeight * 0.5f, z), new Vector3(end - cursor, WallHeight, WallThickness), m);
            }
        }

        // ---------------- Per frame ----------------

        void Update()
        {
            if (drill == null) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            float dt = Time.deltaTime;

            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, -80f, 80f);
            }

            if (kb != null)
            {
                if (kb.rKey.wasPressedThisFrame)
                {
                    Restart();
                    return;
                }
                if (dialOpen) ReadDialKeys(kb);
                else if (!drill.Finished) ReadPlayKeys(kb, dt);
            }

            drill.Tick(dt, new FloorPoint(pos.x, pos.y), phoneHeight);
            SyncVisuals();
            PlaceCamera();
        }

        void ReadPlayKeys(Keyboard kb, float dt)
        {
            Vector2 input = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
            if (input.sqrMagnitude > 1f) input.Normalize();

            float rad = yaw * Mathf.Deg2Rad;
            Vector2 forward = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            Vector2 right = new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad));
            float speed = walkSpeed * (kb.leftShiftKey.isPressed ? 2f : 1f);
            Vector2 step = (forward * input.y + right * input.x) * speed * dt;
            TryMove(new Vector2(pos.x + step.x, pos.y));
            TryMove(new Vector2(pos.x, pos.y + step.y));

            if (kb.cKey.wasPressedThisFrame)
            {
                phoneHeight = phoneHeight > (standingHeight + crouchHeight) * 0.5f ? crouchHeight : standingHeight;
            }
            if (kb.qKey.isPressed) phoneHeight -= 0.8f * dt;
            if (kb.eKey.isPressed) phoneHeight += 0.8f * dt;
            phoneHeight = Mathf.Clamp(phoneHeight, 0.3f, 1.6f);

            if (kb.fKey.wasPressedThisFrame)
            {
                BlockedExitAction action = BlockedExitAction.None;
                if (drill.CanTestDoor) action = BlockedExitAction.TestDoor;
                else if (drill.CanSealDoor) action = BlockedExitAction.SealDoor;
                else if (drill.CanCloseWindow) action = BlockedExitAction.CloseWindow;
                else if (drill.CanSignal) action = BlockedExitAction.Signal;
                if (action != BlockedExitAction.None) drill.StartHold(action);
            }
            if (kb.fKey.wasReleasedThisFrame) drill.StopHold();

            if (kb.oKey.wasPressedThisFrame) drill.OpenDoor();
            if (kb.xKey.wasPressedThisFrame) drill.ClimbOut();
            if (kb.tKey.wasPressedThisFrame && drill.CanCall)
            {
                dialOpen = true;
                dialBuffer = "";
            }
            if (kb.gKey.wasPressedThisFrame) showGuide = !showGuide;
        }

        void ReadDialKeys(Keyboard kb)
        {
            KeyControl[] row =
            {
                kb.digit0Key, kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key,
                kb.digit5Key, kb.digit6Key, kb.digit7Key, kb.digit8Key, kb.digit9Key
            };
            KeyControl[] pad =
            {
                kb.numpad0Key, kb.numpad1Key, kb.numpad2Key, kb.numpad3Key, kb.numpad4Key,
                kb.numpad5Key, kb.numpad6Key, kb.numpad7Key, kb.numpad8Key, kb.numpad9Key
            };
            for (int i = 0; i < 10; i++)
            {
                if ((row[i].wasPressedThisFrame || pad[i].wasPressedThisFrame) && dialBuffer.Length < 6) dialBuffer += i.ToString();
            }
            if (kb.backspaceKey.wasPressedThisFrame && dialBuffer.Length > 0) dialBuffer = dialBuffer.Substring(0, dialBuffer.Length - 1);
            if (kb.escapeKey.wasPressedThisFrame) dialOpen = false;
            if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && dialBuffer.Length > 0)
            {
                drill.Dial(dialBuffer);
                dialBuffer = "";
                if (drill.Called) dialOpen = false;
            }
        }

        void TryMove(Vector2 target)
        {
            target.x = Mathf.Clamp(target.x, 0.25f, scenario.roomWidth - 0.25f);
            target.y = Mathf.Clamp(target.y, 0.25f, scenario.roomDepth - 0.25f);
            foreach (var r in obstacles)
            {
                if (target.x > r.xMin - ObstacleMargin && target.x < r.xMax + ObstacleMargin
                    && target.y > r.yMin - ObstacleMargin && target.y < r.yMax + ObstacleMargin) return;
            }
            pos = target;
        }

        void PlaceCamera()
        {
            if (cam == null) return;
            cam.transform.SetPositionAndRotation(new Vector3(pos.x, phoneHeight, pos.y), Quaternion.Euler(pitch, yaw, 0f));
        }

        void SyncVisuals()
        {
            bool revealed = drill.Revealed;
            if (smoke != null)
            {
                smoke.gameObject.SetActive(revealed);
                if (revealed) smoke.SetHeight(drill.SmokeHeight);
            }
            if (fire != null) fire.gameObject.SetActive(revealed);
            if (fireLight != null)
            {
                fireLight.enabled = revealed;
                fireLight.intensity = 3.5f + 0.8f * Mathf.Sin(Time.time * 9f) + 0.4f * Mathf.Sin(Time.time * 23f);
            }
            if (doorGlow != null) doorGlow.SetActive(revealed);
            if (exitCross != null) exitCross.SetActive(revealed);
            if (towel != null) towel.SetActive(drill.DoorSealed);
            for (int i = 0; i < corridorGlass.Count; i++) corridorGlass[i].SetActive(!drill.IsCorridorWindowOpen(i));

            bool torch = drill.Holding == BlockedExitAction.Signal || (drill.Signaled && !drill.Finished);
            if (signalLight != null)
            {
                signalLight.enabled = torch && cam != null;
                if (cam != null) signalLight.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
            }
            bool rescue = drill.Signaled && drill.Called && (drill.RescueSeconds > 0f || drill.Passed);
            float blink = Mathf.PingPong(Time.time * 4f, 1f);
            if (rescueRed != null) rescueRed.enabled = rescue && blink > 0.5f;
            if (rescueBlue != null) rescueBlue.enabled = rescue && blink <= 0.5f;

            if (guide != null)
            {
                guide.enabled = showGuide && !drill.Finished;
                FloorPoint t = drill.GuideTarget;
                guide.SetPosition(0, new Vector3(pos.x, 0.03f, pos.y));
                guide.SetPosition(1, new Vector3(t.X, 0.03f, t.Z));
            }
        }

        void OnDrillEvent(BlockedExitEvent e)
        {
            Color warn = new Color(1f, 0.8f, 0.25f);
            Color bad = new Color(1f, 0.35f, 0.3f);
            Color good = new Color(0.45f, 0.95f, 0.55f);
            switch (e)
            {
                case BlockedExitEvent.FireRevealed: ShowBanner(VNBlockedExit.Revealed, warn, 5f); break;
                case BlockedExitEvent.DoorHot: ShowBanner(VNBlockedExit.DoorHot, bad, 5f); break;
                case BlockedExitEvent.DoorSealed: ShowBanner(VNBlockedExit.DoorSealed, good, 4f); break;
                case BlockedExitEvent.WindowClosed:
                    if (drill.OpenCorridorWindows > 0) ShowBanner(string.Format(VNBlockedExit.WindowClosedFormat, drill.OpenCorridorWindows), good, 3f);
                    break;
                case BlockedExitEvent.AllWindowsClosed: ShowBanner(VNBlockedExit.AllWindowsClosed, good, 4f); break;
                case BlockedExitEvent.Signaled: ShowBanner(VNBlockedExit.Signaled, good, 4f); break;
                case BlockedExitEvent.Called: ShowBanner(VNBlockedExit.Called, good, 4f); break;
                case BlockedExitEvent.WrongNumber:
                    string last = drill.WrongNumbers.Count > 0 ? drill.WrongNumbers[drill.WrongNumbers.Count - 1] : "";
                    ShowBanner(string.Format(VNBlockedExit.WrongNumberFormat, last), bad, 3f);
                    break;
                case BlockedExitEvent.Rescued: ShowBanner(VNBlockedExit.Rescued, good, 10f); break;
                case BlockedExitEvent.Failed: ShowBanner(VNBlockedExit.FailReason(drill.Fail), bad, 10f); break;
            }
        }

        void ShowBanner(string text, Color color, float seconds)
        {
            banner = text;
            bannerColor = color;
            bannerUntil = Time.time + seconds;
        }

        /// <summary>The standing hint when no timed message is showing.</summary>
        string StandingHint()
        {
            bool atOutside = drill.NearOutsideWindow;
            if (drill.Signaled && drill.Called)
            {
                return atOutside
                    ? string.Format(VNBlockedExit.WaitFormat, Mathf.CeilToInt(Mathf.Max(0f, rules.rescueWaitSeconds - drill.RescueSeconds)))
                    : VNBlockedExit.BackToWindow;
            }
            if (!drill.Revealed) return VNBlockedExit.GoToDoor;
            if (!drill.DoorSealed) return drill.NearDoor ? VNBlockedExit.SealNow : VNBlockedExit.BackToDoor;
            if (drill.OpenCorridorWindows > 0) return string.Format(VNBlockedExit.CloseWindowsFormat, drill.OpenCorridorWindows);
            return VNBlockedExit.GoToOutsideWindow;
        }

        // ---------------- HUD (IMGUI, editor test bench only) ----------------

        void EnsureStyles()
        {
            if (textStyle != null) return;
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            textStyle.normal.textColor = Color.white;
            bigStyle = new GUIStyle(textStyle) { fontSize = 26, fontStyle = FontStyle.Bold };
            bannerStyle = new GUIStyle(textStyle) { fontSize = 17, fontStyle = FontStyle.Bold };
        }

        void OnGUI()
        {
            if (drill == null) return;
            EnsureStyles();

            var panel = new Rect(12f, 12f, 460f, 330f);
            Fill(panel, new Color(0f, 0f, 0f, 0.6f));
            GUILayout.BeginArea(new Rect(panel.x + 12f, panel.y + 8f, panel.width - 24f, panel.height - 16f));
            GUILayout.Label(VNBlockedExit.Title + "\n" + VNBlockedExit.SandboxTag, textStyle);
            GUILayout.Label("Thời gian: " + DrillRules.FormatClock(Mathf.FloorToInt(drill.Elapsed)) + " / " + DrillRules.FormatClock(Mathf.RoundToInt(db.tuning.timeoutSeconds)), textStyle);

            bool timed = Time.time < bannerUntil;
            var prev = GUI.color;
            GUI.color = timed ? bannerColor : Color.white;
            GUILayout.Label(timed ? banner : StandingHint(), bannerStyle);
            GUI.color = prev;

            GUILayout.Label("Dưỡng khí", textStyle);
            Bar(GUILayoutUtility.GetRect(400f, 12f), drill.Air, new Color(0.15f, 0.75f, 0.5f));
            string heights = drill.Revealed
                ? "Lớp khói: " + drill.SmokeHeight.ToString("0.00") + " m · máy: " + phoneHeight.ToString("0.00") + " m"
                : "Chưa có khói trong lớp · máy: " + phoneHeight.ToString("0.00") + " m";
            GUILayout.Label(heights, textStyle);
            if (drill.InSmoke)
            {
                GUI.color = new Color(1f, 0.35f, 0.3f);
                GUILayout.Label(VNBlockedExit.Crouch, bannerStyle);
                GUI.color = prev;
            }
            if (drill.Holding != BlockedExitAction.None)
            {
                Bar(GUILayoutUtility.GetRect(400f, 10f), drill.HoldProgress, new Color(0.3f, 0.6f, 1f));
            }

            if (!drill.Finished)
            {
                if (drill.CanTestDoor) GUILayout.Label("[F giữ] " + VNBlockedExit.ActTest, textStyle);
                else if (drill.CanSealDoor) GUILayout.Label("[F giữ] " + VNBlockedExit.ActSeal, textStyle);
                else if (drill.CanCloseWindow) GUILayout.Label("[F giữ] " + VNBlockedExit.ActCloseWindow, textStyle);
                else if (drill.CanSignal) GUILayout.Label("[F giữ] " + VNBlockedExit.ActSignal, textStyle);
                if (drill.CanOpenDoor) GUILayout.Label("[O] " + VNBlockedExit.ActOpen, textStyle);
                if (drill.CanClimbOut) GUILayout.Label("[X] " + VNBlockedExit.ActClimb, textStyle);
                if (drill.CanCall && !dialOpen) GUILayout.Label("[T] " + VNBlockedExit.ActCall, textStyle);
                if (dialOpen) GUILayout.Label("Số: " + (dialBuffer.Length > 0 ? dialBuffer : "_") + "   " + VNBlockedExit.DialHint, bannerStyle);
            }
            GUILayout.EndArea();

            var help = new Rect(12f, Screen.height - 40f, Screen.width - 24f, 30f);
            Fill(help, new Color(0f, 0f, 0f, 0.5f));
            GUI.Label(new Rect(help.x + 8f, help.y + 5f, help.width - 16f, 24f), VNBlockedExit.Controls, textStyle);

            if (drill.Finished) DrawResult();
        }

        void DrawResult()
        {
            var box = new Rect(Screen.width * 0.5f - 300f, Screen.height * 0.5f - 220f, 600f, 440f);
            Fill(box, new Color(0f, 0f, 0f, 0.82f));
            GUILayout.BeginArea(new Rect(box.x + 20f, box.y + 16f, box.width - 40f, box.height - 32f));
            var prev = GUI.color;
            GUI.color = drill.Passed ? new Color(0.45f, 0.95f, 0.55f) : new Color(1f, 0.4f, 0.35f);
            GUILayout.Label(drill.Passed ? VNBlockedExit.Pass : VNBlockedExit.FailTitle, bigStyle);
            GUI.color = prev;
            if (drill.Passed) GUILayout.Label(VNBlockedExit.Rescued, textStyle);
            else GUILayout.Label(VNBlockedExit.FailReason(drill.Fail), textStyle);
            GUILayout.Label(string.Format(VNBlockedExit.ScoreFormat, Mathf.RoundToInt(drill.Score), drill.Stars, DrillRules.FormatClock(Mathf.FloorToInt(drill.Elapsed))), textStyle);
            GUILayout.Space(8f);
            foreach (var g in drill.Done) GUILayout.Label("• " + VNBlockedExit.Good(g), textStyle);
            foreach (var m in drill.Mistakes) GUILayout.Label("× " + VNBlockedExit.Bad(m), textStyle);
            GUILayout.Space(8f);
            GUILayout.Label(VNBlockedExit.Restart, textStyle);
            GUILayout.EndArea();
        }

        static void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        static void Bar(Rect r, float value, Color c)
        {
            Fill(r, new Color(1f, 1f, 1f, 0.2f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), c);
        }
    }
}
