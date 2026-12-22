using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;

namespace FireSafety
{
    /// <summary>
    /// Scenario 1 (main) "small fire in the classroom" (small_fire), in the real room:
    /// Scan floor -> Mark the door, the burning bin and the extinguisher -> Briefing (practice or test) -> Countdown -> Drill on the new HUD -> Result -> Quiz.
    /// Rules live in ExtinguisherDrill; this part feeds it the phone position and camera direction and turns its state
    /// into AR visuals (SmallFireStage) and the DrillHudKit buttons.
    /// </summary>
    public sealed partial class DrillDirector
    {
        const string SmallFireId = "small_fire";
        const float MinFireDistanceFromDoor = 2f;

        const string FireActPickUp = "pickup";
        const string FireActTrigger = "trigger";
        const string FireActLeave = "leave";
        const string FireMeterFire = "fire";
        const string FireMeterPowder = "powder";

        enum FireMarkStep { Door, Fire, Extinguisher }

        FireMarkStep fireMarkStep;
        Vector3 fireDoor;
        Vector3 fireInward = Vector3.forward;
        Vector3 fireSpot;
        Vector3 fireExtinguisherSpot;
        GameObject fireDoorMarker;
        GameObject fireSpotMarker;
        float fireFloorY;
        ExtinguisherLayout fireLayout;

        ExtinguisherDrill fireDrill;
        SmallFireStage fireStage;
        string fireActionKey;
        string fireHint = string.Empty;
        HudTone fireHintTone = HudTone.Info;
        float fireHintTimer;
        float fireSprayHaptic;
        float fireHeat;
        float fireHaze;
        int fireGuideTenths = -1;
        string fireGuideName;
        string fireGuideLabel = string.Empty;
        float fireHeatHaptic;
        float fireOutTimer;       // the report button waits, so a finger still squeezing does not press it
        // Hands-on extinguisher: tap the gauge, drag the pin out, then the trigger only after the finger is lifted.
        bool fireGaugeOpen;
        bool firePinDragging;
        Vector2 firePinStart;
        float firePinPull;
        float firePinBase;        // pull already reached when this swipe began: short swipes add up
        float firePinSwipeMax;
        bool firePressed;         // press tracking of our own: a pull may begin on the locked trigger button
        Vector2 firePressStart;
        float firePressTime;
        bool firePressMoved;
        bool firePinNeedsLift;    // the finger that answered the gauge question does not pull the pin
        const float FireSqueezeSeconds = 0.45f;
        int firePinTicks;
        float fireStepTime;
        bool fireTriggerNeedsRelease;
        float fireTriggerReadyAt;
        bool fireTriggerArmed;
        bool fireRotating;
        Vector2 fireRotateLast;
        int fireCloseUpStep;      // 0 none, 1 gauge, 2 pin: the view resets when it changes
        readonly System.Collections.Generic.List<HudPart> fireParts = new System.Collections.Generic.List<HudPart>();
        const float FireFallbackSeconds = 6f;

        // Practice shows every hint; the test picks a situation at random and shows none.
        bool firePractice = true;
        FireSituation fireSituation;
        int lastTestSituation = -1;

        // Everything hangs on one AR anchor at the fire, so the tracking corrections move the scene and the rules together.
        ARAnchor fireAnchor;
        Vector3 anchoredDoor;
        Vector3 anchoredExtinguisher;
        Vector3 anchoredInward;

        ExtinguisherTuning FireRules => scenario != null && scenario.extinguisher != null ? scenario.extinguisher : new ExtinguisherTuning();

        bool FireMode => scenario != null && scenario.id == SmallFireId;

        // ---------- marking ----------

        void GoMarkFire()
        {
            ClearStage();
            ClearMarkers();
            ClearBlocked();
            ClearFire();
            SetPlanesVisible(true);
            phase = DrillPhase.MarkOpenings;
            fireMarkStep = FireMarkStep.Door;
            ShowFireMarkScreen(null);
        }

        void ShowFireMarkScreen(string feedback)
        {
            switch (fireMarkStep)
            {
                case FireMarkStep.Door:
                    ui.ShowInstruction(VNExtinguisher.MarkDoorTitle, VNExtinguisher.MarkDoorBody, GoHome);
                    break;
                case FireMarkStep.Fire:
                    ui.ShowInstructionWithButtons(VNExtinguisher.MarkFireTitle, VNExtinguisher.MarkFireBody, VNExtinguisher.MarkAddedDoor, GoHome,
                        (VNExtinguisher.MarkUndo, (System.Action)UndoFireMark));
                    break;
                default:
                    ui.ShowInstructionWithButtons(VNExtinguisher.MarkExtTitle, VNExtinguisher.MarkExtBody, VNExtinguisher.MarkAddedFire, GoHome,
                        (VNExtinguisher.MarkSkip, (System.Action)SkipExtinguisherMark),
                        (VNExtinguisher.MarkUndo, (System.Action)UndoFireMark));
                    break;
            }
            if (feedback != null) ui.SetInstruction(null, feedback);
        }

        void TapMarkFire(Vector2 tap)
        {
            float floorY = LowestFloorY();
            if (float.IsInfinity(floorY) || !RayToFloor(tap, floorY, out Vector3 p))
            {
                ui.SetInstruction(null, VNExtinguisher.MarkFloorMiss);
                return;
            }
            fireFloorY = floorY;
            Vector3 cam = arCamera.transform.position;
            switch (fireMarkStep)
            {
                case FireMarkStep.Door:
                    fireDoor = p;
                    if (!DoorWallInward(p, cam, out fireInward))
                    {
                        fireInward = cam - p;
                        fireInward.y = 0f;
                        if (fireInward.sqrMagnitude < 0.01f)
                        {
                            fireInward = -arCamera.transform.forward;
                            fireInward.y = 0f;
                        }
                    }
                    fireInward.Normalize();
                    fireDoorMarker = FireMarker(p, VNExtinguisher.MarkerDoor, new Color(0.3f, 1f, 0.4f));
                    fireMarkStep = FireMarkStep.Fire;
                    ShowFireMarkScreen(null);
                    break;
                case FireMarkStep.Fire:
                    float d = DrillRules.HorizontalDistance(p, fireDoor);
                    if (d < MinFireDistanceFromDoor)
                    {
                        ui.SetInstruction(null, string.Format(VNExtinguisher.MarkFireTooNearFormat, d));
                        return;
                    }
                    fireSpot = p;
                    fireSpotMarker = FireMarker(p, VNExtinguisher.MarkerFire, new Color(1f, 0.45f, 0.2f));
                    fireMarkStep = FireMarkStep.Extinguisher;
                    ShowFireMarkScreen(null);
                    break;
                default:
                    fireExtinguisherSpot = p;
                    FinishFireMarking();
                    break;
            }
        }

        GameObject FireMarker(Vector3 p, string label, Color color)
        {
            var holder = new GameObject("FireMark_" + label);
            holder.transform.SetParent(transform, false);
            holder.transform.position = p;
            Props.Marker(holder.transform, "Disc", p, color, kit);
            Vector3 toCam = arCamera.transform.position - p;
            toCam.y = 0f;
            Quaternion facing = toCam.sqrMagnitude > 0.001f ? Quaternion.LookRotation(-toCam.normalized, Vector3.up) : Quaternion.identity;
            Shapes.Label(holder.transform, label, Vector3.up * 0.25f, facing, 0.012f, color, kit.Font);
            return holder;
        }

        void SkipExtinguisherMark()
        {
            Vector3 right = Vector3.Cross(Vector3.up, fireInward);
            fireExtinguisherSpot = fireDoor + fireInward * 0.5f + right * 0.7f;
            FinishFireMarking();
        }

        void UndoFireMark()
        {
            if (fireMarkStep == FireMarkStep.Extinguisher)
            {
                if (fireSpotMarker != null) Destroy(fireSpotMarker);
                fireSpotMarker = null;
                fireMarkStep = FireMarkStep.Fire;
            }
            else if (fireMarkStep == FireMarkStep.Fire)
            {
                if (fireDoorMarker != null) Destroy(fireDoorMarker);
                fireDoorMarker = null;
                fireMarkStep = FireMarkStep.Door;
            }
            ShowFireMarkScreen(null);
        }

        void FinishFireMarking()
        {
            Vector3 standIn = fireDoor + fireInward * 0.4f;
            fireLayout = new ExtinguisherLayout
            {
                Door = ToFloor(standIn),
                Fire = ToFloor(fireSpot),
                Extinguisher = ToFloor(fireExtinguisherSpot + fireInward * 0.3f)
            };
            PlaceFireAnchor();
            ShowFireBriefing();
        }

        // ---------- anchor ----------

        void EnsureAnchorManager()
        {
            if (FindAnyObjectByType<ARAnchorManager>() != null) return;
            var origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (origin != null) origin.gameObject.AddComponent<ARAnchorManager>();
        }

        void PlaceFireAnchor()
        {
            DropFireAnchor();
            var go = new GameObject("FireAnchor");
            go.transform.SetPositionAndRotation(new Vector3(fireSpot.x, fireFloorY, fireSpot.z), Quaternion.LookRotation(fireInward, Vector3.up));
            fireAnchor = go.AddComponent<ARAnchor>();
            // If AR drops the anchor, the scene stays where it was last seen.
            fireAnchor.destroyOnRemoval = false;
            Transform t = go.transform;
            anchoredDoor = t.InverseTransformPoint(new Vector3(fireDoor.x, fireFloorY, fireDoor.z));
            anchoredExtinguisher = t.InverseTransformPoint(new Vector3(fireExtinguisherSpot.x, fireFloorY, fireExtinguisherSpot.z));
            anchoredInward = t.InverseTransformDirection(fireInward);
        }

        void DropFireAnchor()
        {
            if (fireAnchor != null) Destroy(fireAnchor.gameObject);
            fireAnchor = null;
        }

        /// <summary>Reads the marked places back from the anchor; the drill holds the same layout object, so its rules follow.</summary>
        void FollowFireAnchor()
        {
            if (fireAnchor == null || fireLayout == null) return;
            Transform t = fireAnchor.transform;
            fireSpot = t.position;
            fireFloorY = t.position.y;
            fireDoor = t.TransformPoint(anchoredDoor);
            fireExtinguisherSpot = t.TransformPoint(anchoredExtinguisher);
            fireInward = t.TransformDirection(anchoredInward);
            fireInward.y = 0f;
            fireInward.Normalize();
            fireLayout.Fire = ToFloor(fireSpot);
            fireLayout.Door = ToFloor(fireDoor + fireInward * 0.4f);
            fireLayout.Extinguisher = ToFloor(fireExtinguisherSpot + fireInward * 0.3f);
        }

        // ---------- briefing ----------

        void ShowFireBriefing()
        {
            ClearFireRun();
            hud.Hide();
            SetPlanesVisible(false);
            if (fireDoorMarker != null) fireDoorMarker.SetActive(false);
            if (fireSpotMarker != null) fireSpotMarker.SetActive(false);
            phase = DrillPhase.Briefing;
            ui.ShowBriefing(VNExtinguisher.BriefTitle, VNExtinguisher.BriefBody,
                VNExtinguisher.BriefTest, VNExtinguisher.BriefTestNote, StartFireTest,
                VNExtinguisher.BriefPractice, new (string, System.Action)[]
                {
                    (VNExtinguisher.SituationSmall, () => StartFirePractice(FireSituation.SmallFire)),
                    (VNExtinguisher.SituationReignite, () => StartFirePractice(FireSituation.Reignition)),
                    (VNExtinguisher.SituationLow, () => StartFirePractice(FireSituation.LowPressure)),
                    (VNExtinguisher.SituationLarge, () => StartFirePractice(FireSituation.LargeFire))
                },
                VN.QuitButton, GoHome);
        }

        void StartFirePractice(FireSituation situation)
        {
            firePractice = true;
            fireSituation = situation;
            BeginFireCountdown();
        }

        /// <summary>A random situation, never the same one twice in a row.</summary>
        void StartFireTest()
        {
            firePractice = false;
            int pick = rng.Next(4);
            if (pick == lastTestSituation) pick = (pick + 1 + rng.Next(3)) % 4;
            lastTestSituation = pick;
            fireSituation = (FireSituation)pick;
            BeginFireCountdown();
        }

        // ---------- countdown and drill ----------

        void BeginFireCountdown()
        {
            ClearStage();
            ClearFireRun();
            ui.HideKeypad();
            hud.Hide();
            if (fireDoorMarker != null) fireDoorMarker.SetActive(false);
            if (fireSpotMarker != null) fireSpotMarker.SetActive(false);

            FollowFireAnchor();
            Vector3 extinguisherWorld = new Vector3(fireExtinguisherSpot.x, fireFloorY, fireExtinguisherSpot.z);
            fireStage = SmallFireStage.Build(transform, kit, new Vector3(fireSpot.x, fireFloorY, fireSpot.z), extinguisherWorld, fireInward, fireSituation);
            if (fireAnchor != null) fireStage.Root.SetParent(fireAnchor.transform, true);
            SetPlanesVisible(false);
            stats.Reset();
            SetOcclusion(FireRules.useOcclusion);
            ApplyEmission();

            Vector3 cam = arCamera.transform.position;
            fireDrill = new ExtinguisherDrill(T, FireRules, fireLayout, new FloorPoint(cam.x, cam.z), cam.y - fireFloorY, fireSituation);
            fireDrill.Changed += OnFireEvent;
            fireActionKey = null;
            fireHint = string.Empty;
            fireHintTimer = 0f;

            phase = DrillPhase.Countdown;
            countdown = T.countdownSeconds;
            countdownShown = -1;
            ui.ShowBigMessage(VN.CountdownPrefix + Mathf.CeilToInt(countdown));
        }

        void StartFireDrill()
        {
            phase = DrillPhase.Drill;
            stats.Reset();
            SetPlanesVisible(false);
            ui.Clear();
            hud.Show(VNExtinguisher.HudTitle + " · " + (firePractice ? VNExtinguisher.ModePractice : VNExtinguisher.ModeTest), firePractice, GoHome);
            fireActionKey = null;
            ResetFireHands();
            // The bell rings once the learner raises the alarm (Hô hoạn).
            sound.StartDrill(false);
        }

        void ResetFireHands()
        {
            fireGaugeOpen = false;
            firePinDragging = false;
            firePinPull = 0f;
            firePinBase = 0f;
            firePinSwipeMax = 0f;
            firePinTicks = 0;
            firePressed = false;
            firePressMoved = false;
            firePinNeedsLift = false;
            fireStepTime = 0f;
            fireTriggerNeedsRelease = false;
            fireTriggerReadyAt = 0f;
            fireTriggerArmed = true;
            fireRotating = false;
            fireCloseUpStep = 0;
            fireParts.Clear();
        }

        void UpdateFireDrill(float dt, bool tapped, Vector2 tap)
        {
            if (fireDrill == null || fireStage == null) return;
            var d = fireDrill;
            FollowFireAnchor();
            Vector3 cam = arCamera.transform.position;

            // Input: hold buttons, and the parts of the held extinguisher (tap the gauge, drag the pin).
            Pointer pointer = Pointer.current;
            bool pressed = pointer != null && pointer.press.isPressed;
            Vector2 pos = pressed ? pointer.position.ReadValue() : Vector2.zero;
            string held = pressed && !hud.KeypadOpen ? hud.HeldActionId(pos) : null;
            // Touching the extinguisher itself takes it, like the button.
            if (held == null && pressed && d.CanPickUp && !hud.KeypadOpen && !hud.IsOverUi(pos)
                && fireStage.TryWallScreen(arCamera, out Vector2 bottle, out float half)
                && Vector2.Distance(pos, bottle) < Mathf.Max(half, Screen.height * 0.06f)) held = FireActPickUp;
            UpdateExtinguisherHands(dt, pressed, pos, tapped, tap);
            held = FilterPinTrigger(d, held);
            // The trigger answers only after the finger that pulled the pin has been lifted and the pin is out of the way.
            if (fireTriggerNeedsRelease && !pressed) fireTriggerNeedsRelease = false;
            fireTriggerArmed = !fireTriggerNeedsRelease && Time.time >= fireTriggerReadyAt;
            if (firePinDragging || (held == FireActTrigger && !fireTriggerArmed)) held = null;

            if (held == FireActPickUp && d.Holding != ExtinguisherAction.PickUp) d.StartHold(ExtinguisherAction.PickUp);
            else if (held == FireActLeave && d.Holding != ExtinguisherAction.LeaveRoom) d.StartHold(ExtinguisherAction.LeaveRoom);
            else if (held != FireActPickUp && held != FireActLeave && d.Holding != ExtinguisherAction.None) d.StopHold();
            d.SetTrigger(held == FireActTrigger);

            Vector3 f = arCamera.transform.forward;
            bool tracking = ARSession.state == ARSessionState.SessionTracking;
            d.Tick(dt, new FloorPoint(cam.x, cam.z), cam.y - fireFloorY, new AimDirection(f.x, f.y, f.z), tracking);
            if (d.Finished)
            {
                FinishFire();
                return;
            }

            fireStage.PinPull01 = firePinPull;
            fireStage.ZoomGauge = fireGaugeOpen;
            fireStage.Sync(d, arCamera, Time.time);
            UpdateFireParts(d);
            sound.SetSpray(d.Spraying, d.Powder01);
            Vector3 toFire = arCamera.transform.InverseTransformDirection(fireSpot - cam);
            sound.SetFirePan(toFire.x / Mathf.Max(0.2f, new Vector2(toFire.x, toFire.z).magnitude));
            sound.Tick(d.FlamesShown && !d.FireOut && !d.LeftRoom ? d.FireDistance : 99f, false, dt,
                Mathf.Lerp(0.35f, 1f, d.FireStrength01) * (d.Situation == FireSituation.LargeFire ? 1.5f : 1f + 0.3f * d.SpreadProgress01), 0.2f);

            if (d.Spraying)
            {
                fireSprayHaptic -= dt;
                if (fireSprayHaptic <= 0f)
                {
                    fireSprayHaptic = 0.15f;
                    Haptics.Play(Haptics.Strength.Light, 0.1f);
                }
            }

            // Top bar, meters, hint, crosshair and guide.
            int left = Mathf.Max(0, Mathf.CeilToInt(FireRules.timeoutSeconds - d.Elapsed));
            hud.SetTimer(left, left <= 30);
            HudSteps steps = HudProgress.Extinguisher(d, firePractice);
            hud.SetProgress(steps.Done, steps.Total, steps.Current);
            if (d.FlamesShown) hud.SetMeter(FireMeterFire, VNExtinguisher.MeterFire, d.FireStrength01, HudProgress.FireLevel(d.FireStrength01));
            if (d.PickedUp && (d.HoldsUsableExtinguisher || d.LeftRoom)) hud.SetMeter(FireMeterPowder, VNExtinguisher.MeterPowder, d.Powder01, HudProgress.Level(d.Powder01));

            fireHintTimer -= dt;
            // Heat: a red edge while too close, in both modes (a real fire would tell you too).
            fireHeat = Mathf.MoveTowards(fireHeat, d.TooCloseNow ? 0.85f : 0f, 2.5f * dt);
            ui.SetHeat(fireHeat);
            // The room fills with smoke as the fire goes on: the view darkens at the edges.
            fireHaze = Mathf.MoveTowards(fireHaze, d.FlamesShown && !d.FireOut && !d.LeftRoom ? 0.65f * d.SpreadProgress01 : 0f, 0.4f * dt);
            ui.SetVignette(fireHaze);
            // Its own timer: the ticks of the spray must not swallow the warning.
            fireHeatHaptic = d.TooCloseNow ? fireHeatHaptic - dt : 0f;
            if (d.TooCloseNow && fireHeatHaptic <= 0f)
            {
                fireHeatHaptic = 0.6f;
                Haptics.Play(Haptics.Strength.Heavy, 0f);
            }
            bool aimNow = d.PinPulled && d.Phase == ExtinguisherPhase.Burning;
            bool blocksExit = aimNow && !d.DoorIsBehind;

            if (firePractice && d.CanPullPin && firePinDragging && firePinPull > 0.15f) hud.SetHint(VNExtinguisher.PinKeepPulling, HudTone.Info);
            else if (fireHintTimer > 0f) hud.SetHint(fireHint, fireHintTone);
            else if (!firePractice) hud.SetHint(VNExtinguisher.TestHint(d), HudTone.Info);
            else if (d.TooCloseNow && !d.ShouldEscape) hud.SetHint(VNExtinguisher.TooClose, HudTone.Danger);
            else if (blocksExit) hud.SetHint(VNExtinguisher.WrongSide, HudTone.Warn);
            else if (d.CanCheckGauge && fireGaugeOpen) hud.SetHint(VNExtinguisher.GaugeAsk, HudTone.Info);
            else if (d.CanSpray && !fireTriggerArmed) hud.SetHint(VNExtinguisher.ReadyToSpray, HudTone.Safe);
            else hud.SetHint(VNExtinguisher.Hint(d, FireRules), HudProgress.ExtinguisherHintTone(d));

            bool aiming = d.CanSpray && d.Phase == ExtinguisherPhase.Burning;
            bool watching = d.Phase == ExtinguisherPhase.Out;
            hud.SetCrosshair(aiming || watching,
                firePractice && (watching ? d.Aim != AimZone.Off && d.Aim != AimZone.High : d.Feedback == AimFeedback.Good),
                watching || !firePractice ? string.Empty : (d.ShouldSweep ? VNExtinguisher.SweepHint : VNExtinguisher.Aim(d.Feedback)));
            UpdateFireGuide(cam);

            fireOutTimer = d.Phase == ExtinguisherPhase.Out ? fireOutTimer + dt : 0f;
            RefreshFireActions();
            hud.SetHoldProgress(held, held == FireActTrigger ? d.Powder01 : d.HoldProgress);
        }

        /// <summary>
        /// Close-up steps with the extinguisher in hand. Gauge: tap the gauge, then answer green or red.
        /// Pin: put a finger on the pin and drag it out along the arrow; it slides with the finger and comes out at 90 %,
        /// springs back if let go earlier. Taps on the other parts explain them. After a while a plain button appears as a fallback.
        /// </summary>
        void UpdateExtinguisherHands(float dt, bool pressed, Vector2 pos, bool tapped, Vector2 tap)
        {
            var d = fireDrill;
            bool closeUp = SmallFireStage.IsCloseUp(d);
            int step = !closeUp ? 0 : d.CanCheckGauge ? 1 : 2;
            if (step != fireCloseUpStep)
            {
                // Each close-up step starts from its own view: gauge towards the learner, then the pin side.
                fireCloseUpStep = step;
                fireStage.ViewYaw = 0f;
                fireStage.ViewPitch = 0f;
                fireRotating = false;
                fireStepTime = 0f;
                firePinNeedsLift = pressed;
            }
            if (closeUp) fireStepTime += dt;
            TrackFirePress(dt, pressed, pos);

            string part = tapped && d.CanCheckGauge && closeUp && fireStage.InspectReady(d) ? hud.PartAt(tap) : null;
            if (part != null)
            {
                if (part == PartGauge) OpenFireGauge();
                else if (part == PartPin) SetFireHint(VNExtinguisher.TipGaugeFirst, HudTone.Info, 2.5f);
                else if (part == PartLever) SetFireHint(VNExtinguisher.TipLeverLater, HudTone.Info, 2.5f);
                else SetFireHint(VNExtinguisher.TipNozzle, HudTone.Info, 2.5f);
            }

            // Pin step: a drag starting anywhere on the view pulls the pin, in any direction. A finger that landed while the
            // bottle was still moving up counts too, and so does one that landed on the locked trigger and then moved.
            if (closeUp && d.CanPullPin && !firePinDragging && firePressed && !firePinNeedsLift && fireStage.InspectReady(d)
                && (!hud.IsOverUi(firePressStart) || (firePressMoved && hud.HeldActionId(firePressStart) == FireActTrigger)))
            {
                StartPinDrag(pos);
            }
            // Gauge step: a drag turns the extinguisher, sideways about its axis, up and down to tilt it.
            if (tapped && closeUp && d.CanCheckGauge && fireStage.InspectReady(d) && !hud.IsOverUi(tap))
            {
                fireRotating = true;
                fireRotateLast = tap;
            }
            if (fireRotating)
            {
                if (!pressed || !closeUp)
                {
                    fireRotating = false;
                }
                else
                {
                    Vector2 delta = pos - fireRotateLast;
                    fireRotateLast = pos;
                    float k = 220f / Mathf.Max(1f, Screen.width);
                    fireStage.ViewYaw = Mathf.Clamp(fireStage.ViewYaw + delta.x * k, -150f, 150f);
                    fireStage.ViewPitch = Mathf.Clamp(fireStage.ViewPitch + delta.y * k, -45f, 60f);
                }
            }

            if (firePinDragging)
            {
                if (!pressed || !d.CanPullPin)
                {
                    firePinDragging = false;
                    if (d.CanPullPin && firePractice && firePinSwipeMax < 0.15f) ExplainFirePart(firePinStart);
                }
                else
                {
                    // Pull = how far the finger has moved, in any direction (x or y), as a share of a tenth of the screen
                    // height: long enough to watch the pin slide out, short enough for a thumb.
                    float full = Mathf.Max(120f, Screen.height * 0.10f);
                    float swipe = (pos - firePinStart).magnitude / full;
                    firePinSwipeMax = Mathf.Max(firePinSwipeMax, swipe);
                    firePinPull = Mathf.Clamp01(firePinBase + swipe);
                    int ticks = Mathf.FloorToInt(firePinPull * 4f);
                    if (ticks > firePinTicks)
                    {
                        firePinTicks = ticks;
                        Haptics.Play(Haptics.Strength.Light, 0f);
                    }
                    if (firePinPull >= 0.9f)
                    {
                        firePinDragging = false;
                        PullFirePin();
                    }
                }
            }
            if (!firePinDragging && !d.PinPulled) firePinPull = Mathf.MoveTowards(firePinPull, 0f, 0.35f * dt);
            if (d.PinPulled) firePinPull = 1f;
        }

        void StartPinDrag(Vector2 at)
        {
            firePinDragging = true;
            firePinStart = at;
            firePinBase = firePinPull;
            firePinSwipeMax = 0f;
            firePinTicks = Mathf.FloorToInt(firePinPull * 4f);
            fireRotating = false;
            Haptics.Play(Haptics.Strength.Light, 0f);
        }

        void TrackFirePress(float dt, bool pressed, Vector2 pos)
        {
            if (pressed && !firePressed)
            {
                firePressStart = pos;
                firePressTime = 0f;
                firePressMoved = false;
            }
            else if (pressed)
            {
                firePressTime += dt;
                if ((pos - firePressStart).magnitude > Mathf.Max(30f, Screen.height * 0.015f)) firePressMoved = true;
            }
            firePressed = pressed;
            if (!pressed) firePinNeedsLift = false;
        }

        /// <summary>While the pin is in, a swipe that starts on the trigger button pulls the pin; only a finger that stays there is a squeeze (and a mistake).</summary>
        string FilterPinTrigger(ExtinguisherDrill d, string held)
        {
            if (held != FireActTrigger || !d.CanPullPin) return held;
            bool squeeze = hud.HeldActionId(firePressStart) == FireActTrigger && !firePressMoved && !firePinNeedsLift && firePressTime >= FireSqueezeSeconds;
            return squeeze ? held : null;
        }

        /// <summary>A touch without a pull: says what the touched part is, or how to pull.</summary>
        void ExplainFirePart(Vector2 at)
        {
            string part = hud.PartAt(at);
            if (part == PartLever) SetFireHint(VNExtinguisher.TipLeverLater, HudTone.Info, 2f);
            else if (part == PartNozzle) SetFireHint(VNExtinguisher.TipNozzle, HudTone.Info, 2f);
            else if (part == PartGauge) SetFireHint(VNExtinguisher.GaugeOk, HudTone.Safe, 2f);
            else fireHintTimer = 0f;
        }

        const string PartGauge = "gauge";
        const string PartPin = "pin";
        const string PartLever = "lever";
        const string PartNozzle = "nozzle";

        void OpenFireGauge()
        {
            if (fireGaugeOpen) return;
            fireGaugeOpen = true;
            fireStage.ViewYaw = 0f;
            fireStage.ViewPitch = 0f;
            sound.Click();
            Haptics.Play(Haptics.Strength.Light, 0f);
            fireActionKey = null;
        }

        void PullFirePin()
        {
            if (fireDrill == null || !fireDrill.CanPullPin) return;
            fireDrill.PullPin();
            // The finger that pulled the pin must come off the screen, and the pin must clear, before the trigger works.
            fireTriggerNeedsRelease = true;
            fireTriggerReadyAt = Time.time + 0.9f;
            fireActionKey = null;
        }

        /// <summary>Dots and labels on the held extinguisher's parts during the close-up steps.</summary>
        void UpdateFireParts(ExtinguisherDrill d)
        {
            fireParts.Clear();
            if (fireStage.InspectReady(d))
            {
                // One label at a time, for the part to use now; the others are dots that explain themselves when touched.
                // The test shows dots only.
                if (d.CanCheckGauge)
                {
                    // Nothing on top of the needle while it is being read.
                    if (!fireGaugeOpen)
                    {
                        AddFirePart(SmallFireStage.Part.Gauge, PartGauge, firePractice ? VNExtinguisher.PartGauge : string.Empty, firePractice, Vector2.zero, -1);
                        AddFirePart(SmallFireStage.Part.Pin, PartPin, string.Empty, false, Vector2.zero, 0);
                        AddFirePart(SmallFireStage.Part.Lever, PartLever, string.Empty, false, Vector2.zero, 0);
                    }
                }
                else
                {
                    Vector2 arrow = Vector2.zero;
                    if (firePractice && !firePinDragging && fireStage.TryPinScreenTravel(arCamera, out Vector2 travel)) arrow = travel;
                    AddFirePart(SmallFireStage.Part.Pin, PartPin, firePractice ? VNExtinguisher.PartPinPull : string.Empty, firePractice, arrow, 2);
                    AddFirePart(SmallFireStage.Part.Lever, PartLever, string.Empty, false, Vector2.zero, 0);
                }
            }
            hud.SetParts(fireParts);
        }

        void AddFirePart(SmallFireStage.Part part, string id, string label, bool active, Vector2 arrow, int side)
        {
            if (!fireStage.TryPartScreen(arCamera, part, out Vector2 screen)) return;
            fireParts.Add(new HudPart { Id = id, Label = label, Screen = screen, Active = active, Arrow = arrow, Side = side });
        }

        void UpdateFireGuide(Vector3 cam)
        {
            var d = fireDrill;
            if (!firePractice || SmallFireStage.IsCloseUp(d))
            {
                // No arrow in the test. Close up, the extinguisher fills the view; the way to the door is not the point now.
                hud.SetGuide(false, 0f, string.Empty, false);
                return;
            }
            FloorPoint t = d.GuideTarget;
            bool toFire = Mathf.Approximately(t.X, fireLayout.Fire.X) && Mathf.Approximately(t.Z, fireLayout.Fire.Z);
            if (toFire || d.LeftRoom)
            {
                hud.SetGuide(false, 0f, string.Empty, false);
                return;
            }
            bool toDoor = Mathf.Approximately(t.X, fireLayout.Door.X) && Mathf.Approximately(t.Z, fireLayout.Door.Z);
            Vector3 to = new Vector3(t.X - cam.x, 0f, t.Z - cam.z);
            Vector3 fwd = arCamera.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = arCamera.transform.up;
            fwd.y = 0f;
            float angle = Vector3.SignedAngle(fwd, to, Vector3.up);
            bool here = toDoor ? d.NearDoor : d.NearExtinguisher;
            string name = toDoor ? VNExtinguisher.GuideDoor : VNExtinguisher.GuideExtinguisher;
            // New text only when the shown distance changes, not every frame.
            int tenths = Mathf.RoundToInt(to.magnitude * 10f);
            if (tenths != fireGuideTenths || name != fireGuideName)
            {
                fireGuideTenths = tenths;
                fireGuideName = name;
                fireGuideLabel = name + " · " + (tenths / 10) + "," + (tenths % 10) + " m";
            }
            hud.SetGuide(true, angle, fireGuideLabel, here);
        }

        /// <summary>Buttons for the current moment; rebuilt only when the set changes.</summary>
        void RefreshFireActions()
        {
            var d = fireDrill;
            HudButton primary = HudButton.None, a = HudButton.None, b = HudButton.None;
            string key;
            if (d.CanCall)
            {
                if (!hud.KeypadOpen) primary = HudButton.Tap("call", VNExtinguisher.ActCall, HudTone.Safe, () => hud.ShowKeypad(OnFireDial, null));
                key = "call" + hud.KeypadOpen;
            }
            else if (d.Phase == ExtinguisherPhase.MustLeave)
            {
                if (d.CanLeave) primary = HudButton.HoldDown(FireActLeave, VNExtinguisher.HudLeave, HudTone.Safe);
                key = "mustleave" + d.CanLeave;
            }
            else if (d.CanReport)
            {
                bool ready = fireOutTimer > 1.5f;
                if (ready) primary = HudButton.Tap("report", VNExtinguisher.HudReport, HudTone.Safe, () => fireDrill.Report());
                key = "report" + ready;
            }
            else if (d.CanPickUp)
            {
                primary = HudButton.HoldDown(FireActPickUp, VNExtinguisher.HudPickUp, HudTone.Safe);
                key = "pickup";
            }
            else if (d.CanCheckGauge)
            {
                if (fireGaugeOpen)
                {
                    a = HudButton.Tap("gauge_green", VNExtinguisher.ActGaugeGreen, HudTone.Safe, () => fireDrill.CheckGauge(true));
                    b = HudButton.Tap("gauge_red", VNExtinguisher.ActGaugeRed, HudTone.Neutral, () => fireDrill.CheckGauge(false));
                }
                else if (fireStepTime > FireFallbackSeconds)
                {
                    a = HudButton.Tap("gauge_open", VNExtinguisher.PartGauge, HudTone.Neutral, OpenFireGauge);
                }
                key = "gauge" + fireGaugeOpen + (fireStepTime > FireFallbackSeconds);
            }
            else if (d.CanPullPin)
            {
                // The trigger is there but locked: squeezing it now is the classic mistake.
                primary = HudButton.HoldDown(FireActTrigger, VNExtinguisher.ActTrigger, HudTone.Neutral);
                // The pin is pulled on the extinguisher itself; a plain button only appears if that does not work out.
                if (fireStepTime > FireFallbackSeconds) a = HudButton.Tap("pin", VNExtinguisher.ActPullPin, HudTone.Neutral, PullFirePin);
                key = "pin" + (fireStepTime > FireFallbackSeconds);
            }
            else if (d.PinPulled && d.PowderLeft > 0f && !d.FireOut)
            {
                if (fireTriggerArmed) primary = HudButton.HoldDown(FireActTrigger, VNExtinguisher.ActTrigger, HudTone.Safe);
                key = "trigger" + fireTriggerArmed;
            }
            else
            {
                key = "none";
            }

            if (d.CanRaiseAlarm && !d.CanCheckGauge)
            {
                var alarm = HudButton.Tap("alarm", VNExtinguisher.ActAlarm, HudTone.Warn, () => fireDrill.RaiseAlarm());
                if (a.IsEmpty) a = alarm; else b = alarm;
                key += "+alarm";
            }
            if (d.CanLeave && d.Phase == ExtinguisherPhase.Burning && b.IsEmpty)
            {
                var leave = HudButton.HoldDown(FireActLeave, VNExtinguisher.ActLeave, HudTone.Neutral);
                if (a.IsEmpty) a = leave; else b = leave;
                key += "+leave";
            }
            if (key == fireActionKey) return;
            fireActionKey = key;
            hud.SetActions(primary, a, b, key);
        }

        void OnFireDial(string number)
        {
            if (fireDrill == null) return;
            fireDrill.Dial(number);
            fireActionKey = null;
        }

        void OnFireEvent(ExtinguisherEvent e)
        {
            switch (e)
            {
                case ExtinguisherEvent.FlamesShown:
                    Buzz.Pulse();
                    break;
                case ExtinguisherEvent.Alarmed:
                    Haptics.Play(Haptics.Strength.Light, 0f);
                    sound.StartAlarm();
                    break;
                case ExtinguisherEvent.PickedUp:
                    Haptics.Play(Haptics.Strength.Medium, 0f);
                    sound.Click();
                    break;
                case ExtinguisherEvent.GaugeOk:
                    sound.Chime();
                    Haptics.Notify(Haptics.Notice.Success);
                    SetFireHint(VNExtinguisher.GaugeOk, HudTone.Safe, 2f);
                    break;
                case ExtinguisherEvent.Reignited:
                    Buzz.Pulse();
                    ui.Flash();
                    sound.StartAlarm();
                    SetFireHint(VNExtinguisher.Reignited, HudTone.Danger, 3f);
                    break;
                case ExtinguisherEvent.SlowReaction:
                    Haptics.Notify(Haptics.Notice.Warning);
                    SetFireHint(VNExtinguisher.SlowReaction, HudTone.Danger, 2.5f);
                    break;
                case ExtinguisherEvent.GaugeRed:
                    sound.Chime();
                    Haptics.Notify(Haptics.Notice.Warning);
                    SetFireHint(VNExtinguisher.NoPressure, HudTone.Danger, 3f);
                    break;
                case ExtinguisherEvent.FireTooLarge:
                    Haptics.Play(Haptics.Strength.Heavy, 0f);
                    SetFireHint(VNExtinguisher.TooLargeTaken, HudTone.Danger, 3f);
                    break;
                case ExtinguisherEvent.TooCloseMistake:
                    ui.Flash();
                    Buzz.Pulse();
                    SetFireHint(VNExtinguisher.TooClose, HudTone.Danger, 2.5f);
                    break;
                case ExtinguisherEvent.WrongSideMistake:
                    ui.Flash();
                    Haptics.Notify(Haptics.Notice.Warning);
                    SetFireHint(VNExtinguisher.WrongSide, HudTone.Warn, 3f);
                    break;
                case ExtinguisherEvent.GaugeWrong:
                    sound.Locked();
                    Haptics.Notify(Haptics.Notice.Error);
                    SetFireHint(VNExtinguisher.GaugeWrong, HudTone.Warn, 4f);
                    break;
                case ExtinguisherEvent.PinPulled:
                    Haptics.Play(Haptics.Strength.Medium, 0f);
                    sound.Click();
                    SetFireHint(VNExtinguisher.PinPulled, HudTone.Safe, 1.2f);
                    break;
                case ExtinguisherEvent.TriggerLocked:
                    sound.Locked();
                    Haptics.Notify(Haptics.Notice.Error);
                    ui.Flash();
                    SetFireHint(VNExtinguisher.TriggerLocked, HudTone.Danger, 2.5f);
                    break;
                case ExtinguisherEvent.Extinguished:
                    Haptics.Notify(Haptics.Notice.Success);
                    sound.SetSpray(false);
                    sound.FadeAlarm();
                    sound.Chime();
                    SetFireHint(VNExtinguisher.Extinguished, HudTone.Safe, 2f);
                    break;
                case ExtinguisherEvent.FireSpread:
                    Buzz.Pulse();
                    sound.StartAlarm();
                    ui.Flash();
                    SetFireHint(VNExtinguisher.Spread, HudTone.Danger, 3f);
                    break;
                case ExtinguisherEvent.SprayStarted:
                    Haptics.Play(Haptics.Strength.Medium, 0f);
                    break;
                case ExtinguisherEvent.WatchDone:
                    sound.Chime();
                    Haptics.Notify(Haptics.Notice.Success);
                    break;
                case ExtinguisherEvent.OutOfPowder:
                    Haptics.Notify(Haptics.Notice.Warning);
                    SetFireHint(VNExtinguisher.OutOfPowder, HudTone.Danger, 3f);
                    break;
                case ExtinguisherEvent.LeftRoom:
                    Haptics.Play(Haptics.Strength.Heavy, 0f);
                    sound.Door();
                    sound.FadeAlarm();
                    break;
                case ExtinguisherEvent.WrongNumber:
                    sound.Locked();
                    Haptics.Notify(Haptics.Notice.Error);
                    string last = fireDrill.WrongNumbers.Count > 0 ? fireDrill.WrongNumbers[fireDrill.WrongNumbers.Count - 1] : string.Empty;
                    SetFireHint(string.Format(VNExtinguisher.WrongNumberFormat, last), HudTone.Warn, 3f);
                    break;
                case ExtinguisherEvent.Failed:
                    ui.Flash();
                    Buzz.Pulse();
                    break;
            }
        }

        void SetFireHint(string text, HudTone tone, float duration)
        {
            fireHint = text;
            fireHintTone = tone;
            fireHintTimer = duration;
        }

        void FinishFire()
        {
            if (phase != DrillPhase.Drill || fireDrill == null) return;
            sound.StopAll();
            sound.Result(fireDrill.Passed);
            Haptics.Notify(fireDrill.Passed ? Haptics.Notice.Success : Haptics.Notice.Error);
            SetPlanesVisible(true);
            ui.SetVignette(0f);
            ui.SetHeat(0f);
            fireHeat = 0f;
            fireHaze = 0f;

            var d = fireDrill;
            string reason = string.Empty;
            if (!d.Passed) reason = d.Fail != ExtinguisherFail.None ? VNExtinguisher.FailReason(d.Fail) : VNBlockedExit.LowScore;

            var r = new DrillResult
            {
                Passed = d.Passed,
                Reason = reason,
                Score = d.Score,
                Stars = d.Stars,
                Seconds = d.Elapsed,
                HazardContacts = 0,
                WrongActions = d.Mistakes.Count,
                MinAir = 1f,
                BreathedSmokeSeconds = 0f,
                FpsAverage = stats.Average,
                FpsMin = stats.MinOrZero,
                UsedExtinguisher = d.SprayStarted,
                Mode = firePractice ? "practice" : "test",
                Situation = d.Situation.ToString(),
                LeaveCause = d.LeaveCause.ToString(),
                PowderUsed = d.SprayedSeconds,
                BaseShare = d.SprayedSeconds > 0f ? d.BaseSeconds / d.SprayedSeconds : 0f,
                SweepShare = d.BaseSeconds > 0f ? d.SweepSeconds / d.BaseSeconds : 0f,
                GaugeMisreads = d.GaugeMisreads,
                ReactionSeconds = d.ReactionSeconds
            };
            foreach (var g in d.Done) r.Actions.Add(new ActionLine(true, VNExtinguisher.Good(g)));
            foreach (var m in d.Mistakes) r.Actions.Add(new ActionLine(false, VNExtinguisher.Bad(m)));
            lastResult = r;
            resultLogged = false;
            phase = DrillPhase.Result;

            var card = new HudResult
            {
                Passed = d.Passed,
                Title = d.Passed ? VNBlockedExit.Pass : VNBlockedExit.FailTitle,
                Subtitle = d.Fail != ExtinguisherFail.None ? reason : (!d.Escaped ? VNExtinguisher.ResultOut
                    : d.Situation == FireSituation.LargeFire || d.LeaveCause == LeaveCause.NoPressure ? VNExtinguisher.ResultRightEscape : VNExtinguisher.ResultEscaped),
                Score = d.Score,
                Stars = d.Stars,
                TimeText = DrillRules.FormatClock(Mathf.FloorToInt(d.Elapsed)),
                Extra = VNExtinguisher.Situation(d.Situation) + (d.SprayStarted ? " · " + VNExtinguisher.PowderUsed(d, FireRules) : string.Empty)
            };
            foreach (var line in r.Actions) card.Lines.Add(line);
            hud.Hide();
            ui.Clear();
            if (fireStage != null) fireStage.Sync(d, arCamera, Time.time);
            hud.ShowResult(card, StartQuiz, Retry, LeaveToHome);
        }

        void ClearFireRun()
        {
            if (fireStage != null) fireStage.Destroy();
            fireStage = null;
            fireDrill = null;
            ResetFireHands();
            if (hud != null) hud.SetParts(null);
        }

        /// <summary>Removes everything of this scenario, marks and anchor included.</summary>
        void ClearFire()
        {
            ClearFireRun();
            if (fireDoorMarker != null) Destroy(fireDoorMarker);
            if (fireSpotMarker != null) Destroy(fireSpotMarker);
            fireDoorMarker = null;
            fireSpotMarker = null;
            fireLayout = null;
            DropFireAnchor();
            SetOcclusion(false);
        }

    }
}
