using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FireSafety
{
    public enum DrillPhase
    {
        Home,
        ScenarioMenu,
        Scan,
        CalibrateStart,
        CalibrateEnd,
        MarkOpenings,
        Briefing,
        Countdown,
        Drill,
        Result,
        Quiz,
        QuizSummary
    }

    /// <summary>
    /// Runs the drills. This file holds the shared flow and scenario 3 (classroom_fire); DrillDirector.BlockedExit.cs holds the
    /// "only exit blocked" scenario (it replaces calibration with marking the real door and windows).
    /// Scenario 3 "Fire in the classroom" (classroom_fire): the learner evacuates physically in a real room.
    /// Flow: Home -> Scenario menu -> Scan floor -> Calibrate S and E -> Countdown -> Drill -> Result -> Quiz -> Summary.
    /// Decision points during the drill are physical actions: stay low under the smoke, avoid the fire and burning Door A,
    /// leave the backpack, do not grab the extinguisher for a spreading fire, exit through Door B, do not go back inside,
    /// and hold at the assembly point.
    /// </summary>
    public sealed partial class DrillDirector : MonoBehaviour
    {
        [Header("Data")]
        public TextAsset scenarioJson;

        [Header("AR")]
        public Camera arCamera;
        public ARRaycastManager raycastManager;
        public ARPlaneManager planeManager;

        [Header("Visuals")]
        public DrillVisualKit kit;

        public DrillPhase Phase => phase;

        sealed class DrillRun
        {
            public float Elapsed;
            public AirTank Air;
            public EntryTrigger FireZone;
            public DwellTrigger BagDwell;
            public EntryTrigger DoorAZone;

            public bool HasFire, HasBag, HasDoorA, HasDoorB, HasAssembly;
            public Vector3 FireCenter, BagPos, DoorAPos, DoorBPos, AssemblyPos;
            public float BagRadius, DoorARadius, DoorBRadius, AssemblyRadius;

            public int Hazards;
            public int Wrong;
            public bool TouchedFire, BagDwelled, PickedBag, UsedExtinguisher, WentDoorA, ReachedDoorB, ReturnedInside;
            public float BreathedSeconds;
            public float AssemblyHold;
            public float PathTimer;
            public readonly List<Vector2> Path = new List<Vector2>();

            public string BaseHint = VN.HintStart;
            public string Hint = VN.HintStart;
            public bool HintWarning;
            public float HintTimer;
            public int ShownSecond = -1;
            public string TimerText = "00:00";
        }

        ScenarioDatabase db;
        DrillTuning T;
        ScenarioDefinition scenario;
        DrillScreens ui;
        DrillHudKit hud;
        AlarmSynth sound;
        readonly FrameStats stats = new FrameStats();
        readonly List<ARRaycastHit> arHits = new List<ARRaycastHit>();
        readonly RaycastHit[] physicsHits = new RaycastHit[8];
        readonly System.Random rng = new System.Random();

        DrillPhase phase = DrillPhase.Home;
        bool floorFound;
        Vector3 startPoint;
        float startEyeHeight;
        GameObject startMarker;
        GameObject endMarker;
        RoomFrame frame;
        ScenarioStage stage;
        float countdown;
        int countdownShown;
        DrillRun run;
        DrillResult lastResult;
        bool resultLogged;

        int[] quizOrder;
        int[] optionOrder;
        int quizIndex;
        int quizCorrect;

        // ---------- lifecycle ----------

        void Start()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (raycastManager == null) raycastManager = FindAnyObjectByType<ARRaycastManager>();
            if (planeManager == null) planeManager = FindAnyObjectByType<ARPlaneManager>();
            if (kit == null) kit = GetComponent<DrillVisualKit>();
            if (kit == null) kit = gameObject.AddComponent<DrillVisualKit>();

            db = scenarioJson != null ? ScenarioDatabase.FromJson(scenarioJson.text) : new ScenarioDatabase();
            T = db.tuning;

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            ui = new DrillScreens(transform, kit.Font);
            hud = new DrillHudKit(transform, kit.Font, 12);
            sound = gameObject.AddComponent<AlarmSynth>();
            hud.Tapped = () =>
            {
                sound.TapTick();
                Haptics.Play(Haptics.Strength.Light);
            };
            EnsureAnchorManager();
            GoHome();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            ui.Tick(Time.unscaledDeltaTime);
            hud.Tick(Time.unscaledDeltaTime);
            if (stats.Tick(Time.unscaledDeltaTime)) ApplyEmission();

            bool tapped = TryGetWorldTap(out Vector2 tap);
            switch (phase)
            {
                case DrillPhase.Scan:
                    UpdateScan(tapped);
                    break;
                case DrillPhase.CalibrateStart:
                    if (tapped) TapCalibrateStart(tap);
                    break;
                case DrillPhase.CalibrateEnd:
                    if (tapped) TapCalibrateEnd(tap);
                    break;
                case DrillPhase.MarkOpenings:
                    if (tapped)
                    {
                        if (FireMode) TapMarkFire(tap);
                        else TapMarkOpening(tap);
                    }
                    break;
                case DrillPhase.Countdown:
                    UpdateCountdown(dt);
                    break;
                case DrillPhase.Drill:
                    if (FireMode) UpdateFireDrill(dt, tapped, tap);
                    else if (BlockedMode) UpdateBlockedDrill(dt);
                    else UpdateDrill(dt, tapped, tap);
                    break;
            }
        }

        bool TryGetWorldTap(out Vector2 position)
        {
            position = default;
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return false;
            position = pointer.position.ReadValue();
            // The new HUD (drill screen, keypad, result card) sits above the old screens and gets the tap first.
            if (hud.HandleTap(position)) return false;
            return !ui.HandleTap(position);
        }

        // ---------- menus ----------

        void GoHome()
        {
            ClearStage();
            ClearMarkers();
            ClearBlocked();
            ClearFire();
            sound.StopAll();
            hud.Hide();
            SetPlanesVisible(true);
            phase = DrillPhase.Home;
            ui.ShowHome(GoScenarioMenu);
        }

        void GoScenarioMenu()
        {
            phase = DrillPhase.ScenarioMenu;
            ui.ShowScenarioMenu(db.scenarios, PickScenario, GoHome);
        }

        void PickScenario(ScenarioDefinition picked)
        {
            if (picked == null || !picked.enabled) return;
            scenario = picked;
            GoScan();
        }

        // ---------- scan and calibration ----------

        void GoScan()
        {
            phase = DrillPhase.Scan;
            floorFound = false;
            SetPlaneDetection();
            SetPlanesVisible(true);
            ui.ShowInstruction(VN.ScanTitle, VN.ScanBody, GoHome);
        }

        void UpdateScan(bool tapped)
        {
            bool found = HasFloorPlane();
            if (found != floorFound)
            {
                floorFound = found;
                ui.SetInstruction(found ? VN.ScanReady : VN.ScanBody, null);
            }
            if (found && tapped) GoAfterScan();
        }

        void GoCalibrateStart()
        {
            ClearStage();
            ClearMarkers();
            SetPlanesVisible(true);
            phase = DrillPhase.CalibrateStart;
            ui.ShowInstruction(VN.CalibStartTitle, VN.CalibStartBody, GoHome);
        }

        void TapCalibrateStart(Vector2 tap)
        {
            if (!TryFloorPoint(tap, out Vector3 point))
            {
                ui.SetInstruction(null, VN.CalibNoFloor);
                return;
            }
            startPoint = point;
            startEyeHeight = arCamera.transform.position.y - point.y;
            startMarker = Props.Marker(transform, "Marker_S", point, new Color(0.2f, 0.85f, 1f), kit);
            phase = DrillPhase.CalibrateEnd;
            ui.ShowInstruction(VN.CalibEndTitle, VN.CalibEndBody, GoHome);
        }

        void TapCalibrateEnd(Vector2 tap)
        {
            if (!TryFloorPoint(tap, out Vector3 point))
            {
                ui.SetInstruction(null, VN.CalibNoFloor);
                return;
            }
            float length = DrillRules.HorizontalDistance(startPoint, point);
            if (!DrillRules.IsRoomLengthValid(length, T))
            {
                ui.SetInstruction(null, string.Format(VN.CalibLengthFormat, length, T.minRoomLength, T.maxRoomLength));
                return;
            }

            // Standing height = the higher of the two eye heights, so calibrating once while crouched cannot lower the smoke.
            float endEyeHeight = arCamera.transform.position.y - point.y;
            frame = RoomFrame.Create(startPoint, point, Mathf.Max(startEyeHeight, endEyeHeight), T);
            endMarker = Props.Marker(transform, "Marker_E", point, new Color(0.3f, 1f, 0.4f), kit);
            BeginCountdown();
        }

        bool HasFloorPlane()
        {
            if (planeManager == null) return false;
            foreach (ARPlane plane in planeManager.trackables)
            {
                if (plane.alignment == PlaneAlignment.HorizontalUp) return true;
            }
            return false;
        }

        float LowestFloorY()
        {
            float lowest = float.PositiveInfinity;
            if (planeManager == null) return lowest;
            foreach (ARPlane plane in planeManager.trackables)
            {
                if (plane.alignment == PlaneAlignment.HorizontalUp && plane.transform.position.y < lowest) lowest = plane.transform.position.y;
            }
            return lowest;
        }

        /// <summary>Raycast to a horizontal plane that is the floor (within 25 cm of the lowest one), ignoring tables and shelves.</summary>
        bool TryFloorPoint(Vector2 screenPoint, out Vector3 point)
        {
            point = default;
            if (raycastManager == null || !raycastManager.Raycast(screenPoint, arHits, TrackableType.PlaneWithinPolygon)) return false;
            float lowest = LowestFloorY();
            for (int i = 0; i < arHits.Count; i++)
            {
                ARRaycastHit hit = arHits[i];
                ARPlane plane = planeManager != null ? planeManager.GetPlane(hit.trackableId) : null;
                if (plane != null && plane.alignment != PlaneAlignment.HorizontalUp) continue;
                if (hit.pose.position.y > lowest + 0.25f) continue;
                point = hit.pose.position;
                return true;
            }
            return false;
        }

        void SetPlanesVisible(bool visible)
        {
            if (planeManager == null) return;
            foreach (ARPlane plane in planeManager.trackables) plane.gameObject.SetActive(visible);
        }

        // ---------- countdown ----------

        void BeginCountdown()
        {
            ClearStage();
            stage = ScenarioStage.Build(scenario, frame, kit, transform);
            ApplyEmission();
            run = CreateRun();
            phase = DrillPhase.Countdown;
            countdown = T.countdownSeconds;
            countdownShown = -1;
            ui.ShowBigMessage(VN.CountdownPrefix + Mathf.CeilToInt(countdown));
        }

        void UpdateCountdown(float dt)
        {
            countdown -= dt;
            int n = Mathf.Max(1, Mathf.CeilToInt(countdown));
            if (n != countdownShown)
            {
                countdownShown = n;
                ui.SetBigMessage(VN.CountdownPrefix + n);
            }
            if (countdown <= 0f) StartDrill();
        }

        DrillRun CreateRun()
        {
            var r = new DrillRun
            {
                Air = new AirTank(T.airDepletionSeconds, T.airRefillRatio),
                FireZone = new EntryTrigger(T.rearmMargin),
                BagDwell = new DwellTrigger(T.bagDwellSeconds, T.rearmMargin),
                DoorAZone = new EntryTrigger(T.rearmMargin)
            };
            foreach (var item in scenario.items)
            {
                if (item == null) continue;
                Vector3 pos = frame.ToWorld(item);
                float radius = frame.Scale(item.radius);
                switch (item.kind)
                {
                    case ItemKind.Fire:
                        r.HasFire = true;
                        r.FireCenter = pos;
                        break;
                    case ItemKind.Bag:
                        r.HasBag = true;
                        r.BagPos = pos;
                        r.BagRadius = radius;
                        break;
                    case ItemKind.DoorA:
                        r.HasDoorA = true;
                        r.DoorAPos = pos;
                        r.DoorARadius = radius;
                        break;
                    case ItemKind.DoorB:
                        r.HasDoorB = true;
                        r.DoorBPos = pos;
                        r.DoorBRadius = radius;
                        break;
                    case ItemKind.Assembly:
                        r.HasAssembly = true;
                        r.AssemblyPos = pos;
                        r.AssemblyRadius = radius;
                        break;
                }
            }
            return r;
        }

        // ---------- drill ----------

        void StartDrill()
        {
            if (FireMode)
            {
                StartFireDrill();
                return;
            }
            if (BlockedMode)
            {
                StartBlockedDrill();
                return;
            }
            phase = DrillPhase.Drill;
            stats.Reset();
            SetPlanesVisible(false);
            ui.ShowHud(GoHome);
            sound.StartDrill();
        }

        void UpdateDrill(float dt, bool tapped, Vector2 tap)
        {
            run.Elapsed += dt;
            Vector3 cam = arCamera.transform.position;

            run.PathTimer += dt;
            if (run.PathTimer >= T.pathSampleInterval)
            {
                run.PathTimer = 0f;
                run.Path.Add(new Vector2(cam.x, cam.z));
            }

            if (tapped) HandleDrillTap(tap, cam);

            // Smoke layer and air.
            float smokeHeight = frame.StandingHeight * DrillRules.SmokeHeightFactor(run.Elapsed, T.smokeStartFactor, T.smokeEndFactor, T.smokeDescentSeconds);
            stage.Smoke.SetHeight(frame.Start.y + smokeHeight);
            bool inSmoke = cam.y - frame.Start.y > smokeHeight;
            run.Air.Tick(inSmoke, dt);
            if (inSmoke)
            {
                run.BreathedSeconds += dt;
                SetHint(VN.HintStayLow, true, 0.3f);
            }
            ui.SetVignette((1f - run.Air.Air) * 0.9f);
            if (run.Air.IsEmpty)
            {
                Buzz.Pulse();
                Finish(false, VN.FailSmoke);
                return;
            }

            // Fire spread, fire zone and lethal core.
            float distFire = 99f;
            if (run.HasFire)
            {
                float radius = frame.Scale(DrillRules.FireRadius(run.Elapsed, T.fireRadiusStart, T.fireRadiusEnd, T.fireSpreadSeconds));
                if (stage.Fire != null) stage.Fire.SetRadius(radius);
                distFire = DrillRules.HorizontalDistance(cam, run.FireCenter);
                if (distFire < frame.Scale(T.fireCoreRadius))
                {
                    Buzz.Pulse();
                    Finish(false, VN.FailBurned);
                    return;
                }
                if (run.FireZone.Update(distFire, radius))
                {
                    run.Hazards++;
                    run.TouchedFire = true;
                    ui.Flash();
                    Buzz.Pulse();
                    SetHint(VN.HintNearFire, true, 2.5f);
                }
                else if (run.FireZone.Inside)
                {
                    SetHint(VN.HintNearFire, true, 0.3f);
                }
            }
            sound.Tick(distFire, inSmoke, dt);

            // Decision: do not stop for belongings (walking past is fine).
            if (run.HasBag && !run.PickedBag)
            {
                if (run.BagDwell.Update(DrillRules.HorizontalDistance(cam, run.BagPos), run.BagRadius, dt))
                {
                    run.Hazards++;
                    run.BagDwelled = true;
                    Buzz.Pulse();
                    SetHint(VN.HintBagDwell, true, 2.5f);
                }
            }

            // Decision: Door A is on fire.
            if (run.HasDoorA && run.DoorAZone.Update(DrillRules.HorizontalDistance(cam, run.DoorAPos), run.DoorARadius))
            {
                if (!run.WentDoorA)
                {
                    run.WentDoorA = true;
                    run.Wrong++;
                }
                ui.Flash();
                Buzz.Pulse();
                SetHint(VN.HintDoorA, true, 2.5f);
            }

            // Door B, then never go back inside.
            if (run.HasDoorB && !run.ReachedDoorB && DrillRules.HorizontalDistance(cam, run.DoorBPos) < run.DoorBRadius)
            {
                run.ReachedDoorB = true;
                run.BaseHint = VN.HintGoAssembly;
                SetHint(VN.HintGoAssembly, false, 2f);
            }
            if (run.ReachedDoorB && !run.ReturnedInside && frame.ToNormalized(cam).y < T.returnInsideV)
            {
                run.ReturnedInside = true;
                run.Wrong++;
                ui.Flash();
                Buzz.Pulse();
                SetHint(VN.HintReturned, true, 2.5f);
            }

            // Assembly point: hold position.
            if (run.HasAssembly)
            {
                float d = DrillRules.HorizontalDistance(cam, run.AssemblyPos);
                if (d < run.AssemblyRadius)
                {
                    run.AssemblyHold += dt;
                    SetHint(run.ReachedDoorB ? VN.HintHoldAssembly : VN.HintSkippedDoorB, !run.ReachedDoorB, 0.3f);
                    if (stage.Assembly != null) stage.Assembly.SetProgress(run.AssemblyHold / Mathf.Max(0.01f, T.assemblyHoldSeconds));
                    if (run.AssemblyHold >= T.assemblyHoldSeconds)
                    {
                        Finish(true, null);
                        return;
                    }
                }
                else if (run.AssemblyHold > 0f)
                {
                    run.AssemblyHold = 0f;
                    if (stage.Assembly != null) stage.Assembly.SetProgress(0f);
                }
            }

            if (run.Elapsed >= T.timeoutSeconds)
            {
                Buzz.Pulse();
                Finish(false, VN.FailTimeout);
                return;
            }

            int second = Mathf.FloorToInt(run.Elapsed);
            if (second != run.ShownSecond)
            {
                run.ShownSecond = second;
                run.TimerText = DrillRules.FormatClock(second);
            }
            run.HintTimer -= dt;
            bool showingTimed = run.HintTimer > 0f;
            ui.UpdateHud(run.TimerText, showingTimed ? run.Hint : run.BaseHint, showingTimed && run.HintWarning, run.Air.Air, stats.Label, stats.PerfLevel > 0);
        }

        /// <summary>Tap decisions: picking up the backpack or grabbing the extinguisher (both wrong for this spreading fire).</summary>
        void HandleDrillTap(Vector2 tap, Vector3 cam)
        {
            Ray ray = arCamera.ScreenPointToRay(tap);
            int count = Physics.RaycastNonAlloc(ray, physicsHits, 8f, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Transform t = physicsHits[i].collider.transform;
                if (stage.Bag != null && stage.Bag.activeSelf && t.IsChildOf(stage.Bag.transform))
                {
                    if (DrillRules.HorizontalDistance(cam, stage.Bag.transform.position) > T.reachDistance) return;
                    run.PickedBag = true;
                    run.Wrong++;
                    stage.Bag.SetActive(false);
                    ui.Flash();
                    Buzz.Pulse();
                    SetHint(VN.HintBagPicked, true, 3f);
                    return;
                }
                if (stage.Extinguisher != null && t.IsChildOf(stage.Extinguisher.transform))
                {
                    if (DrillRules.HorizontalDistance(cam, stage.Extinguisher.transform.position) > T.reachDistance) return;
                    if (!run.UsedExtinguisher)
                    {
                        run.UsedExtinguisher = true;
                        run.Wrong++;
                        ui.Flash();
                        Buzz.Pulse();
                    }
                    SetHint(VN.HintExtinguisher, true, 3.5f);
                    return;
                }
            }
        }

        void SetHint(string text, bool warning, float duration)
        {
            // A timed warning is not replaced by a plain hint.
            if (run.HintTimer > 0f && run.HintWarning && !warning && run.Hint != text) return;
            run.HintTimer = run.Hint == text ? Mathf.Max(run.HintTimer, duration) : duration;
            run.Hint = text;
            run.HintWarning = warning;
        }

        void Finish(bool reachedAssembly, string failReason)
        {
            if (phase != DrillPhase.Drill) return;
            sound.StopAll();
            SetPlanesVisible(true);

            bool failed = !string.IsNullOrEmpty(failReason);
            float score = DrillRules.Score(run.Hazards, run.Wrong, run.Elapsed, T);
            bool passed = DrillRules.IsPass(failed, run.ReachedDoorB, reachedAssembly, score, T.passScore);
            string reason = failReason;
            if (!passed && !failed)
            {
                if (!run.ReachedDoorB) reason = VN.FailMissedDoorB;
                else if (!reachedAssembly) reason = VN.FailNoAssembly;
                else reason = VN.FailLowScore;
            }

            var r = new DrillResult
            {
                Passed = passed,
                Reason = passed ? string.Empty : reason,
                Score = score,
                Stars = DrillRules.Stars(score, passed, T.star3Score, T.star2Score, T.star1Score),
                Seconds = run.Elapsed,
                HazardContacts = run.Hazards,
                WrongActions = run.Wrong,
                MinAir = run.Air.MinAir,
                BreathedSmokeSeconds = run.BreathedSeconds,
                ReachedDoorB = run.ReachedDoorB,
                ReachedAssembly = reachedAssembly,
                TouchedFire = run.TouchedFire,
                BagDwelled = run.BagDwelled,
                PickedBag = run.PickedBag,
                UsedExtinguisher = run.UsedExtinguisher,
                WentDoorA = run.WentDoorA,
                ReturnedInside = run.ReturnedInside,
                FpsAverage = stats.Average,
                FpsMin = stats.MinOrZero
            };

            r.Actions.Add(new ActionLine(run.BreathedSeconds < 1f, run.BreathedSeconds < 1f ? VN.ActStayLowOk : VN.ActStayLowBad));
            r.Actions.Add(new ActionLine(!run.TouchedFire, run.TouchedFire ? VN.ActFireBad : VN.ActFireOk));
            if (run.PickedBag) r.Actions.Add(new ActionLine(false, VN.ActBagPicked));
            else if (run.BagDwelled) r.Actions.Add(new ActionLine(false, VN.ActBagDwell));
            else r.Actions.Add(new ActionLine(true, VN.ActBagOk));
            r.Actions.Add(new ActionLine(!run.UsedExtinguisher, run.UsedExtinguisher ? VN.ActExtBad : VN.ActExtOk));
            r.Actions.Add(new ActionLine(!run.WentDoorA, run.WentDoorA ? VN.ActDoorABad : VN.ActDoorAOk));
            r.Actions.Add(new ActionLine(run.ReachedDoorB, run.ReachedDoorB ? VN.ActDoorBOk : VN.ActDoorBBad));
            if (run.ReachedDoorB) r.Actions.Add(new ActionLine(!run.ReturnedInside, run.ReturnedInside ? VN.ActReturnBad : VN.ActReturnOk));
            r.Actions.Add(new ActionLine(reachedAssembly, reachedAssembly ? VN.ActAssemblyOk : VN.ActAssemblyBad));

            lastResult = r;
            resultLogged = false;
            phase = DrillPhase.Result;
            ui.ShowResult(r, StartQuiz, Retry, LeaveToHome);
        }

        // ---------- result and quiz ----------

        void LogResult(int quizCorrectCount, int quizTotal)
        {
            if (lastResult == null || resultLogged) return;
            resultLogged = true;
            DrillLog.Append(lastResult, scenario != null ? scenario.id : string.Empty, quizCorrectCount, quizTotal);
        }

        void Retry()
        {
            LogResult(0, 0);
            RestartScenario();
        }

        void LeaveToHome()
        {
            LogResult(0, 0);
            GoHome();
        }

        /// <summary>The scenario's own debrief questions, or the shared ones when it has none.</summary>
        QuizQuestion[] ActiveQuiz => scenario != null && scenario.quiz != null && scenario.quiz.Length > 0 ? scenario.quiz : db.quiz;

        void StartQuiz()
        {
            if (ActiveQuiz.Length == 0)
            {
                ShowQuizSummary();
                return;
            }
            phase = DrillPhase.Quiz;
            quizOrder = Shuffled(ActiveQuiz.Length);
            quizIndex = 0;
            quizCorrect = 0;
            ShowQuestion();
        }

        void ShowQuestion()
        {
            QuizQuestion q = ActiveQuiz[quizOrder[quizIndex]];
            optionOrder = Shuffled(q.options.Length);
            var shown = new string[q.options.Length];
            for (int i = 0; i < shown.Length; i++) shown[i] = q.options[optionOrder[i]];
            ui.ShowQuestion(quizIndex, quizOrder.Length, q.question, shown, OnAnswer);
        }

        void OnAnswer(int shownIndex)
        {
            QuizQuestion q = ActiveQuiz[quizOrder[quizIndex]];
            bool correct = optionOrder[shownIndex] == q.correctIndex;
            if (correct) quizCorrect++;
            bool last = quizIndex >= quizOrder.Length - 1;
            string answer = q.correctIndex >= 0 && q.correctIndex < q.options.Length ? q.options[q.correctIndex] : string.Empty;
            ui.ShowAnswer(correct, answer, q.explanation, last, () =>
            {
                if (last)
                {
                    ShowQuizSummary();
                }
                else
                {
                    quizIndex++;
                    ShowQuestion();
                }
            });
        }

        void ShowQuizSummary()
        {
            phase = DrillPhase.QuizSummary;
            int total = quizOrder != null ? quizOrder.Length : 0;
            LogResult(quizCorrect, total);
            ui.ShowQuizSummary(quizCorrect, total, RestartScenario, GoHome);
        }

        int[] Shuffled(int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = i;
            for (int i = n - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int tmp = a[i];
                a[i] = a[j];
                a[j] = tmp;
            }
            return a;
        }

        // ---------- helpers ----------

        void ApplyEmission()
        {
            ApplyBlockedEmission();
            if (stage == null) return;
            if (stage.Fire != null) stage.Fire.SetEmissionScale(stats.EmissionScale);
            if (stage.Smoke != null) stage.Smoke.SetEmissionScale(stats.EmissionScale);
        }

        void ClearStage()
        {
            if (stage != null) stage.Destroy();
            stage = null;
        }

        void ClearMarkers()
        {
            if (startMarker != null) Destroy(startMarker);
            if (endMarker != null) Destroy(endMarker);
            startMarker = null;
            endMarker = null;
        }
    }
}
