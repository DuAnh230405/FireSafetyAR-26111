using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FireSafety
{
    /// <summary>
    /// Scenario "only exit blocked" (blocked_exit), in the real room:
    /// Scan floor -> Mark openings (tap the door threshold, then the lower edge of each window) -> Countdown -> Drill -> Result -> Quiz.
    /// Rules live in BlockedExitDrill; this part feeds it the phone position and turns its state into AR visuals and HUD buttons.
    /// </summary>
    public sealed partial class DrillDirector
    {
        const string BlockedExitId = "blocked_exit";
        const float SameWallTolerance = 0.7f;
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
        readonly List<HudAction> hudActions = new List<HudAction>();
        int hudActionMask = -1;
        MarkedOpening markedDoor;
        Vector3 doorInward = Vector3.forward;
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
        string blockedTimer = "00:00";

        BlockedExitTuning BlockedRules => scenario != null && scenario.blockedExit != null ? scenario.blockedExit : new BlockedExitTuning();

        bool BlockedMode => scenario != null && scenario.id == BlockedExitId;

        // ---------- shared flow hooks (called from DrillDirector.cs) ----------

        void GoAfterScan()
        {
            if (BlockedMode) GoMarkOpenings();
            else GoCalibrateStart();
        }

        /// <summary>Play again: same marks for the blocked-exit scenario, a new S/E calibration for scenario 1.</summary>
        void RestartScenario()
        {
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
            blockedLayout = null;
            markEyeHeight = 0f;
        }

        // ---------- marking the openings ----------

        void GoMarkOpenings()
        {
            ClearStage();
            ClearMarkers();
            ClearBlocked();
            SetPlanesVisible(true);
            phase = DrillPhase.MarkOpenings;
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
            int corridor = CountMarks(OpeningType.CorridorWindow);
            int outside = CountMarks(OpeningType.OutsideWindow);
            string note = string.Format(VNBlockedExit.MarkCountFormat, corridor, outside);
            ui.ShowInstructionWithButtons(VNBlockedExit.MarkWindowsTitle, VNBlockedExit.MarkWindowsBody, note, GoHome,
                (VNBlockedExit.MarkDoneButton, outside > 0 ? (System.Action)FinishMarking : null),
                (VNBlockedExit.MarkUndoButton, (System.Action)UndoMark));
            ui.SetInstruction(null, feedback ?? (outside > 0 ? string.Empty : VNBlockedExit.MarkNeedOutside));
        }

        int CountMarks(OpeningType type)
        {
            int n = 0;
            foreach (var m in marks) if (m.Type == type) n++;
            return n;
        }

        void TapMarkOpening(Vector2 tap)
        {
            float floorY = LowestFloorY();
            if (float.IsInfinity(floorY) || raycastManager == null)
            {
                ui.SetInstruction(null, VNBlockedExit.MarkNoHit);
                return;
            }

            const TrackableType types = TrackableType.PlaneWithinPolygon | TrackableType.PlaneEstimated | TrackableType.FeaturePoint;
            if (!raycastManager.Raycast(tap, arHits, types))
            {
                ui.SetInstruction(null, VNBlockedExit.MarkNoHit);
                return;
            }

            // Nearest usable hit: the floor (horizontal plane near the lowest one) or a wall (vertical plane or feature point above the floor).
            bool onWall = false;
            bool found = false;
            Vector3 hitPoint = default;
            for (int i = 0; i < arHits.Count && !found; i++)
            {
                ARRaycastHit hit = arHits[i];
                ARPlane plane = planeManager != null ? planeManager.GetPlane(hit.trackableId) : null;
                Vector3 p = hit.pose.position;
                if (plane != null && plane.alignment == PlaneAlignment.HorizontalUp)
                {
                    if (p.y > floorY + 0.25f) continue;
                    hitPoint = p;
                    found = true;
                }
                else if (p.y > floorY + 0.05f)
                {
                    hitPoint = p;
                    onWall = true;
                    found = true;
                }
            }
            if (!found)
            {
                ui.SetInstruction(null, VNBlockedExit.MarkNoHit);
                return;
            }

            Vector3 cam = arCamera.transform.position;
            markEyeHeight = Mathf.Max(markEyeHeight, cam.y - floorY);
            var floorPoint = new Vector3(hitPoint.x, floorY, hitPoint.z);
            float bottom = onWall ? hitPoint.y - floorY : -1f;
            BlockedExitTuning rules = BlockedRules;

            if (markedDoor == null)
            {
                if (onWall && OpeningClassifier.ClassifyByBottom(bottom, true, rules) != OpeningType.Door)
                {
                    ui.SetInstruction(null, string.Format(VNBlockedExit.MarkDoorTooHighFormat, bottom));
                    return;
                }
                Vector3 inward = cam - floorPoint;
                inward.y = 0f;
                doorInward = inward.sqrMagnitude > 0.01f ? inward.normalized : arCamera.transform.forward * -1f;
                doorInward.y = 0f;
                doorInward.Normalize();
                markedDoor = AddMark(OpeningType.Door, floorPoint, bottom);
                ShowMarkScreen(string.Format(VNBlockedExit.MarkAddedFormat, VNBlockedExit.OpeningDoor));
                return;
            }

            foreach (var m in marks)
            {
                if (DrillRules.HorizontalDistance(m.Floor, floorPoint) < MinMarkSpacing)
                {
                    ui.SetInstruction(null, VNBlockedExit.MarkTooClose);
                    return;
                }
            }

            // Corridor side = on the door's wall (close to the plane through the door threshold).
            float fromDoorWall = Mathf.Abs(Vector3.Dot(floorPoint - markedDoor.Floor, doorInward));
            bool sameWall = fromDoorWall < SameWallTolerance;
            OpeningType type;
            if (onWall)
            {
                type = OpeningClassifier.ClassifyByBottom(bottom, sameWall, rules);
                if (type == OpeningType.Door)
                {
                    ui.SetInstruction(null, string.Format(VNBlockedExit.MarkLooksLikeDoorFormat, bottom));
                    return;
                }
                if (type == OpeningType.Unknown)
                {
                    ui.SetInstruction(null, string.Format(VNBlockedExit.MarkUnknownFormat, bottom));
                    return;
                }
            }
            else
            {
                type = sameWall ? OpeningType.CorridorWindow : OpeningType.OutsideWindow;
            }

            AddMark(type, floorPoint, bottom);
            string name = type == OpeningType.CorridorWindow ? VNBlockedExit.OpeningCorridor : VNBlockedExit.OpeningOutside;
            if (onWall) name += string.Format(VNBlockedExit.BottomFormat, bottom);
            ShowMarkScreen(string.Format(VNBlockedExit.MarkAddedFormat, name));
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
            if (marks.Count == 0) return;
            var last = marks[marks.Count - 1];
            marks.RemoveAt(marks.Count - 1);
            if (last.Marker != null) Destroy(last.Marker);
            if (last == markedDoor) markedDoor = null;
            ShowMarkScreen(null);
        }

        void FinishMarking()
        {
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
            blockedStage = BlockedExitStage.Build(transform, kit, T, markedDoor.Floor, doorInward, corridorPoints, corridorBottoms, far, blockedStandingHeight);
            ApplyEmission();

            Vector3 cam = arCamera.transform.position;
            blocked = new BlockedExitDrill(T, BlockedRules, blockedLayout, blockedStandingHeight, new FloorPoint(cam.x, cam.z));
            blocked.Changed += OnBlockedEvent;
            blockedBreathed = 0f;
            blockedHint = VNBlockedExit.Alarm;
            blockedHintWarning = true;
            blockedHintTimer = 0f;
            blockedShownSecond = -1;
            blockedTimer = "00:00";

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
            ui.ShowActionHud(GoHome);
            hudActionMask = -1;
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
            if (pointer != null && pointer.press.isPressed) heldId = ui.HeldActionId(pointer.position.ReadValue());
            BlockedExitAction want = ActionFromId(heldId);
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

            blockedStage.Sync(blocked, cam, true, Time.time);
            float distFire = blocked.Revealed ? DrillRules.HorizontalDistance(cam, blockedStage.FirePosition) : 99f;
            sound.Tick(distFire, blocked.InSmoke, dt);

            RefreshBlockedActions();
            ui.SetHoldProgress(blocked.Holding != BlockedExitAction.None ? heldId : null, blocked.HoldProgress);

            int second = Mathf.FloorToInt(blocked.Elapsed);
            if (second != blockedShownSecond)
            {
                blockedShownSecond = second;
                blockedTimer = DrillRules.FormatClock(second);
            }
            blockedHintTimer -= dt;
            bool timed = blockedHintTimer > 0f;
            string hint = timed ? blockedHint : VNBlockedExit.StandingHint(blocked, BlockedRules);
            ui.UpdateHud(blockedTimer, hint, timed && blockedHintWarning, blocked.Air, stats.Label, stats.PerfLevel > 0);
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

        /// <summary>Context buttons for where the learner stands; rebuilt only when the set changes.</summary>
        void RefreshBlockedActions()
        {
            var d = blocked;
            bool keypadOpen = ui.KeypadOpen;
            int mask = (d.CanTestDoor ? 1 : 0) | (d.CanOpenDoor ? 2 : 0) | (d.CanSealDoor ? 4 : 0) | (d.CanCloseWindow ? 8 : 0)
                | (d.CanSignal ? 16 : 0) | (d.CanClimbOut ? 32 : 0) | (d.CanCall && !keypadOpen ? 64 : 0);
            if (mask == hudActionMask) return;
            hudActionMask = mask;

            hudActions.Clear();
            if (d.CanTestDoor) hudActions.Add(HudAction.HoldButton(ActTestId, VNBlockedExit.ActTest, DrillScreens.ActionBlue));
            if (d.CanSealDoor) hudActions.Add(HudAction.HoldButton(ActSealId, VNBlockedExit.ActSeal, DrillScreens.ActionGreen));
            if (d.CanOpenDoor) hudActions.Add(HudAction.Tap("open", VNBlockedExit.ActOpen, DrillScreens.ActionRed, OnOpenDoorTapped));
            if (d.CanCloseWindow) hudActions.Add(HudAction.HoldButton(ActCloseId, VNBlockedExit.ActCloseWindow, DrillScreens.ActionGreen));
            if (d.CanSignal) hudActions.Add(HudAction.HoldButton(ActSignalId, VNBlockedExit.ActSignal, DrillScreens.ActionGreen));
            if (d.CanClimbOut) hudActions.Add(HudAction.Tap("climb", VNBlockedExit.ActClimb, DrillScreens.ActionRed, OnClimbTapped));
            if (d.CanCall && !keypadOpen) hudActions.Add(HudAction.Tap("call", VNBlockedExit.ActCall, DrillScreens.ActionBlue, () => ui.ShowKeypad(OnDial)));
            ui.SetActions(hudActions, mask.ToString());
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
            if (blocked.Called) ui.HideKeypad();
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
                    Buzz.Pulse();
                    SetBlockedHint(VNBlockedExit.DoorHot, true, 4f);
                    break;
                case BlockedExitEvent.DoorSealed:
                    SetBlockedHint(VNBlockedExit.DoorSealed, false, 3f);
                    break;
                case BlockedExitEvent.WindowClosed:
                    if (blocked.OpenCorridorWindows > 0) SetBlockedHint(string.Format(VNBlockedExit.WindowClosedFormat, blocked.OpenCorridorWindows), false, 2.5f);
                    break;
                case BlockedExitEvent.AllWindowsClosed:
                    SetBlockedHint(VNBlockedExit.AllWindowsClosed, false, 3f);
                    break;
                case BlockedExitEvent.Signaled:
                    SetBlockedHint(VNBlockedExit.Signaled, false, 3f);
                    break;
                case BlockedExitEvent.Called:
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
            ui.ShowResult(r, StartQuiz, Retry, LeaveToHome);
        }

        void ApplyBlockedEmission()
        {
            if (blockedStage != null) blockedStage.SetEmissionScale(stats.EmissionScale);
        }
    }
}
