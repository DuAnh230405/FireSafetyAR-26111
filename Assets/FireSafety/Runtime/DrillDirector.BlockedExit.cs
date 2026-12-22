using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FireSafety
{
    /// <summary>
    /// Scenario 2 "only exit blocked" (blocked_exit), in the real room:
    /// Scan floor -> Mark openings (tap the door threshold, then the lower edge of each window) -> Countdown -> Drill -> Result -> Quiz.
    /// Rules live in BlockedExitDrill; this part feeds it the phone position and turns its state into AR visuals and HUD buttons.
    /// </summary>
    public sealed partial class DrillDirector
    {
        const string BlockedExitId = "blocked_exit";
        const float MinMarkSpacing = 0.4f;

        const string ActTestId = "test";
        const string ActSealId = "seal";
        const string ActCloseId = "close";
        const string ActSignalId = "signal";

        sealed class MarkedOpening
        {
            public OpeningType Type;
            public Vector3 Floor;
            public float Bottom = -1f;
            public GameObject Marker;
        }

        readonly List<MarkedOpening> marks = new List<MarkedOpening>();
        int hudActionMask = -1;
        MarkedOpening markedDoor;
        Vector3 doorInward = Vector3.forward;
        bool handleMarked;
        OpeningType windowMarkType = OpeningType.CorridorWindow;

        // Hand gestures on the door handle: touch and hold = back of the hand on the door; drag down = turn the handle.
        bool handleTouch;
        bool handleTesting;
        Vector2 handleTouchStart;
        float handleTurn;
        float handleHapticTimer;
        int handleTurnStep;
        Vector3 handlePoint;
        GameObject handleMarker;
        float planeHideTimer;
        AROcclusionManager occlusion;
        float markEyeHeight;

        BlockedExitDrill blocked;
        BlockedExitStage blockedStage;
        BlockedExitLayout blockedLayout;
        float blockedStandingHeight;
        float blockedBreathed;
        string blockedHint = string.Empty;
        bool blockedHintWarning;
        float blockedHintTimer;
        int blockedShownSecond = -1;
        const string AirMeterId = "air";

        BlockedExitTuning BlockedRules => scenario != null && scenario.blockedExit != null ? scenario.blockedExit : new BlockedExitTuning();

        bool BlockedMode => scenario != null && scenario.id == BlockedExitId;

        // ---------- shared flow hooks (called from DrillDirector.cs) ----------

        void GoAfterScan()
        {
            if (FireMode) GoMarkFire();
            else if (BlockedMode) GoMarkOpenings();
            else GoCalibrateStart();
        }

        /// <summary>Play again: same marks for the blocked-exit scenario, a new S/E calibration for scenario 3 (classroom_fire).</summary>
        void RestartScenario()
        {
            if (FireMode)
            {
                if (fireLayout != null) ShowFireBriefing();
                else GoMarkFire();
                return;
            }
            if (BlockedMode)
            {
                if (blockedLayout != null) BeginBlockedCountdown();
                else GoMarkOpenings();
            }
            else
            {
                GoCalibrateStart();
            }
        }

        void SetPlaneDetection()
        {
            if (planeManager == null) return;
            planeManager.requestedDetectionMode = BlockedMode
                ? PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical
                : PlaneDetectionMode.Horizontal;
        }

        /// <summary>Removes the run and its visuals; keeps the marked openings.</summary>
        void ClearBlockedRun()
        {
            if (blockedStage != null) blockedStage.Destroy();
            blockedStage = null;
            blocked = null;
        }

        /// <summary>Removes everything of the blocked-exit scenario, marks included.</summary>
        void ClearBlocked()
        {
            ClearBlockedRun();
            foreach (var m in marks)
            {
                if (m.Marker != null) Destroy(m.Marker);
            }
            marks.Clear();
            markedDoor = null;
            if (handleMarker != null) Destroy(handleMarker);
            handleMarker = null;
            handleMarked = false;
            blockedLayout = null;
            markEyeHeight = 0f;
            SetOcclusion(false);
        }

        // ---------- marking the openings ----------

        void GoMarkOpenings()
        {
            ClearStage();
            ClearMarkers();
            ClearBlocked();
            SetPlanesVisible(true);
            phase = DrillPhase.MarkOpenings;
            windowMarkType = OpeningType.CorridorWindow;
            ShowMarkScreen(null);
        }

        void ShowMarkScreen(string feedback)
        {
            if (markedDoor == null)
            {
                ui.ShowInstruction(VNBlockedExit.MarkDoorTitle, VNBlockedExit.MarkDoorBody, GoHome);
                if (feedback != null) ui.SetInstruction(null, feedback);
                return;
            }
            if (!handleMarked)
            {
                ui.ShowInstructionWithButtons(VNBlockedExit.MarkHandleTitle, VNBlockedExit.MarkHandleBody, string.Format(VNBlockedExit.MarkAddedFormat, VNBlockedExit.OpeningDoor), GoHome,
                    (VNBlockedExit.MarkHandleSkip, (System.Action)SkipHandle),
                    (VNBlockedExit.MarkUndoButton, (System.Action)UndoMark));
                if (feedback != null) ui.SetInstruction(null, feedback);
                return;
            }
            int corridor = CountMarks(OpeningType.CorridorWindow);
            int outside = CountMarks(OpeningType.OutsideWindow);
            string note = string.Format(VNBlockedExit.MarkCountFormat, corridor, outside);
            bool corridorMode = windowMarkType == OpeningType.CorridorWindow;
            ui.ShowMarkWindows(VNBlockedExit.MarkWindowsTitle, VNBlockedExit.MarkWindowsBody, note, GoHome, corridorMode,
                corridorMode ? VNBlockedExit.MarkTypeCorridorOn : VNBlockedExit.MarkTypeCorridor,
                corridorMode ? VNBlockedExit.MarkTypeOutside : VNBlockedExit.MarkTypeOutsideOn,
                () => { windowMarkType = OpeningType.CorridorWindow; ShowMarkScreen(VNBlockedExit.MarkTypeNowCorridor); },
                () => { windowMarkType = OpeningType.OutsideWindow; ShowMarkScreen(VNBlockedExit.MarkTypeNowOutside); },
                VNBlockedExit.MarkDoneButton, outside > 0 ? (System.Action)FinishMarking : null,
                VNBlockedExit.MarkUndoButton, UndoMark);
            ui.SetInstruction(null, feedback ?? (outside > 0 ? string.Empty : VNBlockedExit.MarkNeedOutside));
        }

        int CountMarks(OpeningType type)
        {
            int n = 0;
            foreach (var m in marks) if (m.Type == type) n++;
            return n;
        }

        /// <summary>Where the tap ray meets the floor plane (y = floorY), in front of the camera and within 12 m.</summary>
        bool RayToFloor(Vector2 tap, float floorY, out Vector3 point)
        {
            point = default;
            Ray ray = arCamera.ScreenPointToRay(tap);
            if (ray.direction.y > -0.02f) return false;
            float t = (floorY - ray.origin.y) / ray.direction.y;
            if (t <= 0f || t > 12f) return false;
            point = ray.origin + ray.direction * t;
            point.y = floorY;
            return true;
        }

        void TapMarkOpening(Vector2 tap)
        {
            float floorY = LowestFloorY();
            if (float.IsInfinity(floorY))
            {
                ui.SetInstruction(null, VNBlockedExit.MarkNoHit);
                return;
            }
            Vector3 cam = arCamera.transform.position;
            markEyeHeight = Mathf.Max(markEyeHeight, cam.y - floorY);
            BlockedExitTuning rules = BlockedRules;

            // Step 1: the door threshold, straight from the tap ray and the floor plane (glass doors give no AR hits).
            if (markedDoor == null)
            {
                if (!RayToFloor(tap, floorY, out Vector3 threshold))
                {
                    ui.SetInstruction(null, VNBlockedExit.MarkFloorMiss);
                    return;
                }
                if (!DoorWallInward(threshold, cam, out Vector3 inward))
                {
                    inward = cam - threshold;
                    inward.y = 0f;
                    if (inward.sqrMagnitude < 0.01f)
                    {
                        inward = -arCamera.transform.forward;
                        inward.y = 0f;
                    }
                }
                doorInward = inward.normalized;
                markedDoor = AddMark(OpeningType.Door, threshold, 0f);
                handleMarked = false;
                ShowMarkScreen(null);
                return;
            }

            // Step 1b: the handle, where the tap ray meets the door's plane.
            if (!handleMarked)
            {
                var doorPlane = new Plane(doorInward, markedDoor.Floor);
                Ray ray = arCamera.ScreenPointToRay(tap);
                if (!doorPlane.Raycast(ray, out float enter) || enter > 8f)
                {
                    ui.SetInstruction(null, VNBlockedExit.MarkHandleMiss);
                    return;
                }
                Vector3 p = ray.GetPoint(enter);
                float h = p.y - markedDoor.Floor.y;
                Vector3 side = p - markedDoor.Floor;
                side.y = 0f;
                if (h < rules.handleMinHeight || h > rules.handleMaxHeight)
                {
                    ui.SetInstruction(null, string.Format(VNBlockedExit.MarkHandleBadFormat, h));
                    return;
                }
                if (side.magnitude > 1.2f)
                {
                    ui.SetInstruction(null, VNBlockedExit.MarkHandleMiss);
                    return;
                }
                SetHandle(p);
                ShowMarkScreen(VNBlockedExit.MarkHandleAdded);
                return;
            }

            // Step 2: windows. A wall hit at window height measures the lower edge; anything lower counts as the floor under the window.
            bool measured = false;
            bool found = false;
            Vector3 floorPoint = default;
            float bottom = -1f;
            const TrackableType types = TrackableType.PlaneWithinPolygon | TrackableType.PlaneEstimated | TrackableType.FeaturePoint;
            if (raycastManager != null && raycastManager.Raycast(tap, arHits, types))
            {
                for (int i = 0; i < arHits.Count && !found; i++)
                {
                    ARRaycastHit hit = arHits[i];
                    ARPlane plane = planeManager != null ? planeManager.GetPlane(hit.trackableId) : null;
                    Vector3 p = hit.pose.position;
                    float h = p.y - floorY;
                    if (plane != null && plane.alignment == PlaneAlignment.HorizontalUp && h > 0.25f) continue; // a table or a shelf
                    floorPoint = new Vector3(p.x, floorY, p.z);
                    found = true;
                    if (h >= rules.windowMinBottom)
                    {
                        measured = true;
                        bottom = h;
                    }
                }
            }
            if (!found)
            {
                if (!RayToFloor(tap, floorY, out floorPoint))
                {
                    ui.SetInstruction(null, VNBlockedExit.MarkNoHit);
                    return;
                }
            }

            foreach (var m in marks)
            {
                if (DrillRules.HorizontalDistance(m.Floor, floorPoint) < MinMarkSpacing)
                {
                    ui.SetInstruction(null, VNBlockedExit.MarkTooClose);
                    return;
                }
            }

            // The learner says which row this window belongs to (corridor side or car-park side).
            OpeningType type = windowMarkType;

            AddMark(type, floorPoint, bottom);
            string name = type == OpeningType.CorridorWindow ? VNBlockedExit.OpeningCorridor : VNBlockedExit.OpeningOutside;
            if (measured) name += string.Format(VNBlockedExit.BottomFormat, bottom);
            ShowMarkScreen(string.Format(VNBlockedExit.MarkAddedFormat, name));
        }

        /// <summary>
        /// Into-the-room direction from the AR wall plane at the door (perpendicular to the wall), so the door glow,
        /// sign and handle line up with the real wall. False when no vertical plane was found there.
        /// </summary>
        bool DoorWallInward(Vector3 threshold, Vector3 cam, out Vector3 inward)
        {
            inward = Vector3.zero;
            if (planeManager == null) return false;
            float best = 0.5f;
            bool found = false;
            foreach (ARPlane plane in planeManager.trackables)
            {
                if (plane.alignment != PlaneAlignment.Vertical) continue;
                Vector3 n = plane.normal;
                n.y = 0f;
                if (n.sqrMagnitude < 0.5f) continue;
                n.Normalize();
                Vector3 offset = threshold - plane.center;
                offset.y = 0f;
                float distance = Mathf.Abs(Vector3.Dot(offset, n));
                if (distance > best) continue;
                Vector3 along = Vector3.Cross(Vector3.up, n);
                if (Mathf.Abs(Vector3.Dot(offset, along)) > plane.extents.x + 1.5f) continue;
                best = distance;
                Vector3 toCam = cam - threshold;
                toCam.y = 0f;
                inward = Vector3.Dot(toCam, n) >= 0f ? n : -n;
                found = true;
            }
            return found;
        }

        void SkipHandle()
        {
            if (markedDoor == null) return;
            BlockedExitTuning rules = BlockedRules;
            Vector3 right = Vector3.Cross(Vector3.up, doorInward);
            SetHandle(markedDoor.Floor + right * rules.defaultHandleSide + Vector3.up * rules.defaultHandleHeight);
            ShowMarkScreen(VNBlockedExit.MarkHandleAdded);
        }

        void SetHandle(Vector3 p)
        {
            handlePoint = p;
            handleMarked = true;
            if (handleMarker != null) Destroy(handleMarker);
            handleMarker = Props.Marker(transform, "Mark_Handle", p, new Color(1f, 0.35f, 0.2f), kit);
            handleMarker.transform.position = p;
            handleMarker.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);
        }

        MarkedOpening AddMark(OpeningType type, Vector3 floorPoint, float bottom)
        {
            Color color;
            string label;
            switch (type)
            {
                case OpeningType.Door:
                    color = new Color(0.3f, 1f, 0.4f);
                    label = VNBlockedExit.MarkerDoor;
                    break;
                case OpeningType.CorridorWindow:
                    color = new Color(1f, 0.75f, 0.2f);
                    label = VNBlockedExit.MarkerCorridor;
                    break;
                default:
                    color = new Color(0.3f, 0.6f, 1f);
                    label = VNBlockedExit.MarkerOutside;
                    break;
            }
            var holder = new GameObject("Mark_" + type);
            holder.transform.SetParent(transform, false);
            holder.transform.position = floorPoint;
            Props.Marker(holder.transform, "Disc", floorPoint, color, kit);
            Vector3 toCam = arCamera.transform.position - floorPoint;
            toCam.y = 0f;
            Quaternion facing = toCam.sqrMagnitude > 0.001f ? Quaternion.LookRotation(-toCam.normalized, Vector3.up) : Quaternion.identity;
            Shapes.Label(holder.transform, label, Vector3.up * 0.25f, facing, 0.012f, color, kit.Font);

            var m = new MarkedOpening { Type = type, Floor = floorPoint, Bottom = bottom, Marker = holder };
            marks.Add(m);
            return m;
        }

        void UndoMark()
        {
            if (markedDoor != null && handleMarked && marks.Count == 1)
            {
                handleMarked = false;
                if (handleMarker != null) Destroy(handleMarker);
                handleMarker = null;
                ShowMarkScreen(null);
                return;
            }
            if (marks.Count == 0) return;
            var last = marks[marks.Count - 1];
            marks.RemoveAt(marks.Count - 1);
            if (last.Marker != null) Destroy(last.Marker);
            if (last == markedDoor)
            {
                markedDoor = null;
                handleMarked = false;
                if (handleMarker != null) Destroy(handleMarker);
                handleMarker = null;
            }
            ShowMarkScreen(null);
        }

        void FinishMarking()
        {
            if (markedDoor != null && !handleMarked) SkipHandle();
            if (markedDoor == null || CountMarks(OpeningType.OutsideWindow) == 0)
            {
                ui.SetInstruction(null, VNBlockedExit.MarkNeedOutside);
                return;
            }
            BlockedExitTuning rules = BlockedRules;
            float stand = rules.standOffWall;
            var corridor = new List<FloorPoint>();
            var outside = new List<FloorPoint>();
            foreach (var m in marks)
            {
                if (m.Type == OpeningType.CorridorWindow) corridor.Add(ToFloor(m.Floor + doorInward * stand));
                else if (m.Type == OpeningType.OutsideWindow) outside.Add(ToFloor(m.Floor - doorInward * stand));
            }
            blockedLayout = new BlockedExitLayout
            {
                Door = ToFloor(markedDoor.Floor + doorInward * stand),
                CorridorWindows = corridor.ToArray(),
                OutsideWindows = outside.ToArray()
            };
            float eye = markEyeHeight > 0f ? markEyeHeight : arCamera.transform.position.y - markedDoor.Floor.y;
            blockedStandingHeight = Mathf.Clamp(eye, T.minStandingHeight, T.maxStandingHeight);
            BeginBlockedCountdown();
        }

        static FloorPoint ToFloor(Vector3 p)
        {
            return new FloorPoint(p.x, p.z);
        }

        // ---------- countdown and drill ----------

        void BeginBlockedCountdown()
        {
            ClearStage();
            ClearBlockedRun();
            ui.HideKeypad();
            hud.Hide();

            var corridorPoints = new List<Vector3>();
            var corridorBottoms = new List<float>();
            Vector3 far = markedDoor.Floor + doorInward * 5f;
            float farDistance = 0f;
            foreach (var m in marks)
            {
                if (m.Type == OpeningType.CorridorWindow)
                {
                    corridorPoints.Add(m.Floor);
                    corridorBottoms.Add(m.Bottom);
                }
                else if (m.Type == OpeningType.OutsideWindow)
                {
                    float d = Vector3.Dot(m.Floor - markedDoor.Floor, doorInward);
                    if (d > farDistance)
                    {
                        farDistance = d;
                        far = markedDoor.Floor + doorInward * d;
                    }
                }
            }
            if (!handleMarked) SkipHandle();
            blockedStage = BlockedExitStage.Build(transform, kit, T, markedDoor.Floor, doorInward, handlePoint, corridorPoints, corridorBottoms, far, blockedStandingHeight);
            SetMarksVisible(false);
            SetPlanesVisible(false);
            ApplyEmission();

            Vector3 cam = arCamera.transform.position;
            blocked = new BlockedExitDrill(T, BlockedRules, blockedLayout, blockedStandingHeight, new FloorPoint(cam.x, cam.z));
            blocked.Changed += OnBlockedEvent;
            blockedBreathed = 0f;
            blockedHint = VNBlockedExit.Alarm;
            blockedHintWarning = true;
            blockedHintTimer = 0f;
            blockedShownSecond = -1;

            phase = DrillPhase.Countdown;
            countdown = T.countdownSeconds;
            countdownShown = -1;
            ui.ShowBigMessage(VN.CountdownPrefix + Mathf.CeilToInt(countdown));
        }

        void StartBlockedDrill()
        {
            phase = DrillPhase.Drill;
            stats.Reset();
            SetPlanesVisible(false);
            // New HUD (DrillHudKit): translucent top bar, one hint, KHÍ THỞ meter, round main button in thumb reach.
            ui.Clear();
            hud.Show(VNBlockedExit.HudTitle, true, GoHome);
            hud.SetMeter(AirMeterId, VNBlockedExit.AirMeter, 1f, HudTone.Safe);
            hudActionMask = -1;
            planeHideTimer = 0f;
            SetOcclusion(BlockedRules.useOcclusion);
            handleTouch = false;
            handleTesting = false;
            handleTurn = 0f;
            handleTurnStep = 0;
            sound.StartDrill();
            SetBlockedHint(VNBlockedExit.Alarm, true, 4f);
        }

        void UpdateBlockedDrill(float dt)
        {
            if (blocked == null || blockedStage == null) return;
            Vector3 cam = arCamera.transform.position;
            float floorY = blockedStage.FloorY;

            // Hold buttons: the action runs while a finger stays on its button.
            string heldId = null;
            Pointer pointer = Pointer.current;
            bool pressed = pointer != null && pointer.press.isPressed;
            Vector2 pointerPos = pressed ? pointer.position.ReadValue() : Vector2.zero;
            if (pressed) heldId = hud.HeldActionId(pointerPos);
            UpdateHandleGesture(pressed, pressed && pointer.press.wasPressedThisFrame, pointerPos, dt);
            if (blocked.Finished)
            {
                FinishBlocked();
                return;
            }
            BlockedExitAction want = ActionFromId(heldId);
            if (want == BlockedExitAction.None && handleTesting) want = BlockedExitAction.TestDoor;
            if (want != BlockedExitAction.None)
            {
                if (blocked.Holding != want) blocked.StartHold(want);
            }
            else if (blocked.Holding != BlockedExitAction.None)
            {
                blocked.StopHold();
            }

            bool tracking = ARSession.state == ARSessionState.SessionTracking;
            blocked.Tick(dt, new FloorPoint(cam.x, cam.z), cam.y - floorY, tracking);
            if (blocked.Finished)
            {
                FinishBlocked();
                return;
            }

            if (blocked.InSmoke)
            {
                blockedBreathed += dt;
                SetBlockedHint(VNBlockedExit.Crouch, true, 0.3f);
            }
            ui.SetVignette((1f - blocked.Air) * 0.9f);

            blockedStage.Sync(blocked, cam, Time.time);
            var pose = handleTouch
                ? (handleTurn > 0.12f ? BlockedExitStage.HandPose.Grip : BlockedExitStage.HandPose.BackOfHand)
                : (blocked.Holding == BlockedExitAction.TestDoor ? BlockedExitStage.HandPose.BackOfHand : BlockedExitStage.HandPose.None);
            blockedStage.SetHand(pose, handleTurn, dt);
            HandleHaptics(pose, dt);
            UpdateGuide(cam);

            // Planes found during the drill would show their dots: hide them every half second.
            planeHideTimer -= dt;
            if (planeHideTimer <= 0f)
            {
                planeHideTimer = 0.5f;
                SetPlanesVisible(false);
            }
            float distFire = blocked.Revealed ? DrillRules.HorizontalDistance(cam, blockedStage.FirePosition) : 99f;
            sound.Tick(distFire, blocked.InSmoke, dt);

            RefreshBlockedActions();
            hud.SetHoldProgress(blocked.Holding != BlockedExitAction.None ? heldId : null, blocked.HoldProgress);

            // Top bar: time left (amber in the last 30 s) and the six progress dots.
            int left = Mathf.Max(0, Mathf.CeilToInt(T.timeoutSeconds - blocked.Elapsed));
            if (left != blockedShownSecond)
            {
                blockedShownSecond = left;
                hud.SetTimer(left, left <= 30);
            }
            HudSteps steps = HudProgress.BlockedExit(blocked);
            hud.SetProgress(steps.Done, steps.Total, steps.Current);
            hud.SetMeter(AirMeterId, VNBlockedExit.AirMeter, blocked.Air, HudProgress.Level(blocked.Air));

            blockedHintTimer -= dt;
            bool timed = blockedHintTimer > 0f;
            string hint = timed ? blockedHint : VNBlockedExit.StandingHint(blocked, BlockedRules);
            HudTone tone = HudTone.Info;
            if (timed && blockedHintWarning) tone = hint == VNBlockedExit.DoorHot || hint == VNBlockedExit.HandleStillHot ? HudTone.Danger : HudTone.Warn;
            hud.SetHint(hint, tone);
        }

        /// <summary>
        /// Touch and hold on the virtual handle: the back of the hand goes on the door (same as holding "Thử cửa").
        /// Dragging down from the handle turns it; a full turn opens the door.
        /// </summary>
        void UpdateHandleGesture(bool pressed, bool pressedNow, Vector2 pos, float dt)
        {
            if (!pressed || hud.KeypadOpen)
            {
                handleTouch = false;
                handleTesting = false;
                handleTurn = Mathf.MoveTowards(handleTurn, 0f, dt * 4f);
                handleTurnStep = 0;
                return;
            }
            if (!handleTouch)
            {
                if (!pressedNow || hud.IsOverUi(pos) || !TouchesHandle(pos)) return;
                if (!blocked.NearDoor)
                {
                    SetBlockedHint(VNBlockedExit.HandleTooFar, false, 2f);
                    return;
                }
                handleTouch = true;
                handleTouchStart = pos;
                handleTurn = 0f;
                handleTurnStep = 0;
                Haptics.Play(Haptics.Strength.Light);
                if (blocked.DoorTested) SetBlockedHint(VNBlockedExit.HandleStillHot, true, 2.5f);
            }

            // Downward drag of about 12 % of the screen height turns the handle all the way.
            float drag = (handleTouchStart.y - pos.y) / Mathf.Max(1f, Screen.height * 0.12f);
            handleTurn = Mathf.Clamp01(drag);
            int step = Mathf.FloorToInt(handleTurn * 4f);
            if (step > handleTurnStep)
            {
                handleTurnStep = step;
                Haptics.Play(Haptics.Strength.Light, 0.03f);
            }
            handleTesting = handleTurn < 0.12f && blocked.CanTestDoor;
            if (handleTurn >= 0.98f && blocked.CanOpenDoor)
            {
                Haptics.Play(Haptics.Strength.Heavy, 0f);
                blocked.OpenDoor();
            }
        }

        /// <summary>True when the touch is on the handle as seen on screen, with a generous margin.</summary>
        bool TouchesHandle(Vector2 pos)
        {
            Vector3 h = blockedStage.HandleCenter;
            Vector3 sp = arCamera.WorldToScreenPoint(h);
            if (sp.z <= 0.05f || sp.z > 2.5f) return false;
            Vector3 edge = arCamera.WorldToScreenPoint(h + arCamera.transform.right * 0.15f);
            float radius = Mathf.Max(Screen.height * 0.07f, ((Vector2)edge - (Vector2)sp).magnitude);
            return ((Vector2)sp - pos).magnitude <= radius;
        }

        /// <summary>Heat felt through the hand: taps that get stronger once the door is known to be hot.</summary>
        void HandleHaptics(BlockedExitStage.HandPose pose, float dt)
        {
            if (pose == BlockedExitStage.HandPose.None) return;
            handleHapticTimer -= dt;
            if (handleHapticTimer > 0f) return;
            bool hot = blocked.Revealed || blocked.DoorTested;
            handleHapticTimer = hot ? 0.3f : 0.6f;
            Haptics.Play(hot ? Haptics.Strength.Medium : Haptics.Strength.Light);
        }

        static BlockedExitAction ActionFromId(string id)
        {
            switch (id)
            {
                case ActTestId: return BlockedExitAction.TestDoor;
                case ActSealId: return BlockedExitAction.SealDoor;
                case ActCloseId: return BlockedExitAction.CloseWindow;
                case ActSignalId: return BlockedExitAction.Signal;
                default: return BlockedExitAction.None;
            }
        }

        /// <summary>
        /// Buttons for where the learner stands, rebuilt only when the set changes. The safe action of the moment is the
        /// round main button (bottom right, thumb reach); dangerous actions (open the door, climb out) are red secondary
        /// buttons placed farther from the thumb; "Gọi điện" is a grey secondary button.
        /// </summary>
        void RefreshBlockedActions()
        {
            var d = blocked;
            bool keypadOpen = hud.KeypadOpen;
            int mask = (d.CanTestDoor ? 1 : 0) | (d.CanOpenDoor ? 2 : 0) | (d.CanSealDoor ? 4 : 0) | (d.CanCloseWindow ? 8 : 0)
                | (d.CanSignal ? 16 : 0) | (d.CanClimbOut ? 32 : 0) | (d.CanCall && !keypadOpen ? 64 : 0);
            if (mask == hudActionMask) return;
            hudActionMask = mask;

            HudButton primary = HudButton.None;
            if (d.CanSealDoor) primary = HudButton.HoldDown(ActSealId, VNBlockedExit.HudSeal, HudTone.Safe);
            else if (d.CanTestDoor) primary = HudButton.HoldDown(ActTestId, VNBlockedExit.HudTest, HudTone.Safe);
            else if (d.CanCloseWindow) primary = HudButton.HoldDown(ActCloseId, VNBlockedExit.HudCloseWindow, HudTone.Safe);
            else if (d.CanSignal) primary = HudButton.HoldDown(ActSignalId, VNBlockedExit.HudSignal, HudTone.Safe);

            // Slot A is the lower one (nearer the thumb): the call button; slot B above it: the dangerous action.
            HudButton call = d.CanCall && !keypadOpen ? HudButton.Tap("call", VNBlockedExit.ActCall, HudTone.Neutral, () => hud.ShowKeypad(OnDial, null)) : HudButton.None;
            HudButton danger = HudButton.None;
            if (d.CanOpenDoor) danger = HudButton.Tap("open", VNBlockedExit.ActOpen, HudTone.Danger, OnOpenDoorTapped);
            else if (d.CanClimbOut) danger = HudButton.Tap("climb", VNBlockedExit.ActClimb, HudTone.Danger, OnClimbTapped);

            HudButton a = call.IsEmpty ? danger : call;
            HudButton b = call.IsEmpty ? HudButton.None : danger;
            hud.SetActions(primary, a, b, mask.ToString());
        }

        void OnOpenDoorTapped()
        {
            if (blocked != null) blocked.OpenDoor();
        }

        void OnClimbTapped()
        {
            if (blocked != null) blocked.ClimbOut();
        }

        void OnDial(string number)
        {
            if (blocked == null) return;
            blocked.Dial(number);
            hudActionMask = -1;
        }

        void OnBlockedEvent(BlockedExitEvent e)
        {
            switch (e)
            {
                case BlockedExitEvent.FireRevealed:
                    Buzz.Pulse();
                    SetBlockedHint(VNBlockedExit.Revealed, true, 4f);
                    break;
                case BlockedExitEvent.DoorHot:
                    ui.Flash();
                    Haptics.Play(Haptics.Strength.Heavy, 0f);
                    SetBlockedHint(VNBlockedExit.DoorHot, true, 4f);
                    break;
                case BlockedExitEvent.DoorSealed:
                    Haptics.Play(Haptics.Strength.Medium, 0f);
                    sound.Chime();
                    SetBlockedHint(VNBlockedExit.DoorSealed, false, 3f);
                    break;
                case BlockedExitEvent.WindowClosed:
                    sound.Click();
                    if (blocked.OpenCorridorWindows > 0) SetBlockedHint(string.Format(VNBlockedExit.WindowClosedFormat, blocked.OpenCorridorWindows), false, 2.5f);
                    break;
                case BlockedExitEvent.AllWindowsClosed:
                    sound.Chime();
                    SetBlockedHint(VNBlockedExit.AllWindowsClosed, false, 3f);
                    break;
                case BlockedExitEvent.Signaled:
                    sound.Chime();
                    SetBlockedHint(VNBlockedExit.Signaled, false, 3f);
                    break;
                case BlockedExitEvent.Called:
                    sound.Chime();
                    SetBlockedHint(VNBlockedExit.Called, false, 3f);
                    break;
                case BlockedExitEvent.WrongNumber:
                    Buzz.Pulse();
                    string last = blocked.WrongNumbers.Count > 0 ? blocked.WrongNumbers[blocked.WrongNumbers.Count - 1] : string.Empty;
                    SetBlockedHint(string.Format(VNBlockedExit.WrongNumberFormat, last), true, 3f);
                    break;
                case BlockedExitEvent.Failed:
                    ui.Flash();
                    Buzz.Pulse();
                    break;
            }
        }

        void SetBlockedHint(string text, bool warning, float duration)
        {
            // A timed warning is not replaced by a plain hint.
            if (blockedHintTimer > 0f && blockedHintWarning && !warning && blockedHint != text) return;
            blockedHintTimer = blockedHint == text ? Mathf.Max(blockedHintTimer, duration) : duration;
            blockedHint = text;
            blockedHintWarning = warning;
        }

        void FinishBlocked()
        {
            if (phase != DrillPhase.Drill || blocked == null) return;
            sound.StopAll();
            SetPlanesVisible(true);
            ui.HideKeypad();
            ui.SetVignette(0f);
            SetOcclusion(false);

            var d = blocked;
            string reason = string.Empty;
            if (!d.Passed) reason = d.Fail != BlockedExitFail.None ? VNBlockedExit.FailReason(d.Fail) : VNBlockedExit.LowScore;

            var r = new DrillResult
            {
                Passed = d.Passed,
                Reason = reason,
                Score = d.Score,
                Stars = d.Stars,
                Seconds = d.Elapsed,
                HazardContacts = 0,
                WrongActions = d.Mistakes.Count,
                MinAir = d.MinAir,
                BreathedSmokeSeconds = blockedBreathed,
                FpsAverage = stats.Average,
                FpsMin = stats.MinOrZero
            };
            foreach (var g in d.Done) r.Actions.Add(new ActionLine(true, VNBlockedExit.Good(g)));
            foreach (var m in d.Mistakes) r.Actions.Add(new ActionLine(false, VNBlockedExit.Bad(m)));
            if (d.Fail != BlockedExitFail.None) r.Actions.Add(new ActionLine(false, VNBlockedExit.FailReason(d.Fail)));

            lastResult = r;
            resultLogged = false;
            phase = DrillPhase.Result;

            var card = new HudResult
            {
                Passed = d.Passed,
                Title = d.Passed ? VNBlockedExit.Pass : VNBlockedExit.FailTitle,
                Subtitle = d.Passed ? VNBlockedExit.Rescued : reason,
                Score = d.Score,
                Stars = d.Stars,
                TimeText = DrillRules.FormatClock(Mathf.FloorToInt(d.Elapsed)),
                Extra = string.Format(VNBlockedExit.MinAirFormat, Mathf.RoundToInt(d.MinAir * 100f))
            };
            foreach (var g in d.Done) card.Lines.Add(new ActionLine(true, VNBlockedExit.Good(g)));
            foreach (var m in d.Mistakes) card.Lines.Add(new ActionLine(false, VNBlockedExit.Bad(m)));
            hud.Hide();
            ui.Clear();
            hud.ShowResult(card, StartQuiz, Retry, LeaveToHome);
        }

        /// <summary>Turns the on-screen arrow toward the guide target and names it with its distance.</summary>
        void UpdateGuide(Vector3 cam)
        {
            if (blocked.Finished)
            {
                hud.SetGuide(false, 0f, string.Empty, false);
                return;
            }
            FloorPoint t = blocked.GuideTarget;
            Vector3 to = new Vector3(t.X - cam.x, 0f, t.Z - cam.z);
            Vector3 fwd = arCamera.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = arCamera.transform.up;
            fwd.y = 0f;
            float angle = Vector3.SignedAngle(fwd, to, Vector3.up);
            bool here = blocked.AtGuideTarget;
            GuideKind kind = blocked.GuideTargetKind;
            int tenths = Mathf.RoundToInt(to.magnitude * 10f);
            if (tenths != guideTenths || kind != guideKindShown || here != guideHereShown)
            {
                guideTenths = tenths;
                guideKindShown = kind;
                guideHereShown = here;
                guideText = VNBlockedExit.GuideLabel(kind, tenths / 10f, here);
            }
            hud.SetGuide(true, angle, guideText, here);
        }

        int guideTenths = -1;
        GuideKind guideKindShown;
        bool guideHereShown;
        string guideText = string.Empty;

        void SetMarksVisible(bool visible)
        {
            foreach (var m in marks)
            {
                if (m.Marker != null) m.Marker.SetActive(visible);
            }
            if (handleMarker != null) handleMarker.SetActive(visible);
        }

        /// <summary>LiDAR occlusion: real walls hide the virtual fire behind them (glass mostly does not). Needs a depth-capable iPhone.</summary>
        void SetOcclusion(bool on)
        {
            if (arCamera == null) return;
            if (on)
            {
                if (occlusion == null) occlusion = arCamera.GetComponent<AROcclusionManager>();
                if (occlusion == null) occlusion = arCamera.gameObject.AddComponent<AROcclusionManager>();
                occlusion.requestedEnvironmentDepthMode = EnvironmentDepthMode.Fastest;
                occlusion.requestedOcclusionPreferenceMode = OcclusionPreferenceMode.PreferEnvironmentOcclusion;
                occlusion.enabled = true;
            }
            else if (occlusion != null)
            {
                occlusion.requestedEnvironmentDepthMode = EnvironmentDepthMode.Disabled;
                occlusion.enabled = false;
            }
        }

        void ApplyBlockedEmission()
        {
            if (blockedStage != null) blockedStage.SetEmissionScale(stats.EmissionScale);
            if (fireStage != null)
            {
                fireStage.SetEmissionScale(stats.EmissionScale);
                // Depth costs the most: give it up last.
                if (stats.PerfLevel >= 2) SetOcclusion(false);
            }
        }
    }
}
