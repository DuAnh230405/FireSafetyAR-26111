using System;
using System.Collections.Generic;

namespace FireSafety
{
    /// <summary>A direction in the drill's floor frame (x = right, y = up, z = forward). Need not be normalised.</summary>
    public readonly struct AimDirection
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        public AimDirection(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>Direction from a phone at (from, height) towards a point (to, targetHeight).</summary>
        public static AimDirection Towards(FloorPoint from, float height, FloorPoint to, float targetHeight)
        {
            return new AimDirection(to.X - from.X, targetHeight - height, to.Z - from.Z);
        }
    }

    /// <summary>Where the extinguisher drill takes place: the room's door, the burning bin and the wall-mounted extinguisher.</summary>
    public sealed class ExtinguisherLayout
    {
        public FloorPoint Door;
        public FloorPoint Fire;
        public FloorPoint Extinguisher;
    }

    /// <summary>Signs of a fire that the learner is told about, because AR has no smell and no heat.</summary>
    public enum FireSign { None, Smell, Smoke, Heat, Embers, Clearing, BehindDoor }

    /// <summary>Where the centre of the screen points, relative to the fire.</summary>
    public enum AimZone
    {
        Off,     // not at the fire at all
        Base,    // the base of the flames, or the floor right in front of them
        Flames,  // the flames above the base
        Low,     // the floor short of the fire
        High     // above the flames
    }

    /// <summary>One-line aim hint for the crosshair.</summary>
    public enum AimFeedback
    {
        Good,
        PointAtFire,
        AimLower,
        AimHigher,
        MoveCloser,
        StepBack
    }

    /// <summary>What the learner faces; only the first one can be put out.</summary>
    public enum FireSituation
    {
        SmallFire,    // small fire, good extinguisher: put it out
        LowPressure,  // small fire, gauge in the red: do not use it, leave
        LargeFire,    // already too big when the flames show: leave at once
        Reignition    // small fire that flares up again after it looked out: keep watching, spray again
    }

    /// <summary>Why the learner has to leave.</summary>
    public enum LeaveCause
    {
        None,
        Spread,
        OutOfPowder,
        NoPressure,
        TooLarge
    }

    public enum ExtinguisherPhase
    {
        Smouldering,  // smoke only
        Burning,
        Out,          // put out, now watch it
        MustLeave,    // spread, or powder ran out with the fire still burning
        Finished
    }

    /// <summary>What the learner should do next (for the practice-mode hint and progress dots).</summary>
    public enum ExtinguisherStep
    {
        RaiseAlarm,
        GetExtinguisher,
        CheckGauge,
        PullPin,
        Aim,
        Squeeze,
        Sweep,
        CoolEmbers,
        Watch,
        Report,
        RingBell,
        GoToDoor,
        LeaveRoom,
        Call
    }

    public enum ExtinguisherAction
    {
        None,
        PickUp,
        LeaveRoom
    }

    public enum ExtinguisherEvent
    {
        FlamesShown,
        Alarmed,
        PickedUp,
        GaugeOk,
        GaugeWrong,
        GaugeRed,        // read correctly: the gauge is in the red, leave
        EmbersOut,       // powder on the embers: it will not come back
        BellRung,
        Reignited,       // the fire that looked out burns again
        SlowReaction,
        FireTooLarge,    // the learner took the extinguisher to a large fire
        TooCloseMistake,
        WrongSideMistake,
        PinPulled,
        TriggerLocked,
        SprayStarted,
        SprayStopped,
        Extinguished,
        WatchDone,
        FireSpread,
        OutOfPowder,
        LeftRoom,
        Called,
        WrongNumber,
        Reported,
        Failed
    }

    public enum ExtinguisherFail
    {
        None,
        StayedAfterSpread,
        TimeUp,
        LeftEmbers,
        Burned           // stood right at the fire and did not step back
    }

    public enum ExtinguisherGood
    {
        RaisedAlarm,
        CheckedGauge,
        PulledPin,
        AimedAtBase,
        Swept,
        Extinguished,
        Watched,
        LeftAndClosedDoor,
        Called114,
        RightDecision,
        HandledReignition,
        CooledEmbers,
        RangBell
    }

    public enum ExtinguisherMistake
    {
        NoAlarm,
        TriggerWithPin,
        WrongSide,
        WastedPowder,
        TooClose,
        NotWatched,
        WrongNumber,
        FoughtLargeFire,
        SlowToLeave,
        SlowToReact,
        NoBell
    }

    /// <summary>
    /// Rules of the "small fire in the classroom" drill, with no scene access so they can be unit tested.
    /// A bin catches fire; the learner raises the alarm, takes the extinguisher, checks the gauge and uses PASS
    /// (pull the pin, aim at the base, squeeze, sweep). If the fire spreads or the powder runs out, the learner
    /// must leave, close the door and call 114. The caller feeds position, phone height and the camera's
    /// forward direction every frame and forwards button presses and the trigger state.
    /// </summary>
    public sealed class ExtinguisherDrill
    {
        readonly DrillTuning tuning;
        readonly ExtinguisherTuning rules;
        readonly ExtinguisherLayout layout;
        readonly List<ExtinguisherGood> done = new List<ExtinguisherGood>();
        readonly List<ExtinguisherGood> missing = new List<ExtinguisherGood>();
        readonly List<ExtinguisherMistake> mistakes = new List<ExtinguisherMistake>();
        readonly List<string> wrongNumbers = new List<string>();

        bool triggerDown;
        bool hasYaw;
        float lastYaw;
        float lastTurnTime = float.NegativeInfinity;
        float closeSeconds;

        public event Action<ExtinguisherEvent> Changed;

        public FireSituation Situation { get; }
        public LeaveCause LeaveCause { get; private set; }
        /// <summary>The fire has flared up again after it looked out.</summary>
        public bool Reignited { get; private set; }
        /// <summary>It looks out, but dark smoke shows that it can burn again.</summary>
        public bool EmbersLeft => Situation == FireSituation.Reignition && !Reignited && !EmbersCooled && Phase == ExtinguisherPhase.Out;
        /// <summary>The learner saw the dark smoke and sprayed the embers in time.</summary>
        public bool EmbersCooled { get; private set; }
        float emberSeconds;
        // The burst that put the fire out has to end first; cooling the embers is a decision of its own.
        bool triggerSpent;
        /// <summary>Seconds from the flare-up until powder hit the base again; negative until then.</summary>
        public float ReactionSeconds { get; private set; } = -1f;
        float outSeconds;
        float seenSeconds;
        float reigniteSeconds;
        /// <summary>What the needle really shows.</summary>
        public bool GaugeIsGreen => Situation != FireSituation.LowPressure && rules.gaugeGreen;
        /// <summary>Wrong answers given while reading the gauge.</summary>
        public int GaugeMisreads { get; private set; }

        public float Elapsed { get; private set; }
        public FloorPoint Player { get; private set; }
        public float PhoneHeight { get; private set; }

        public ExtinguisherPhase Phase { get; private set; } = ExtinguisherPhase.Smouldering;
        /// <summary>The learner has shouted "fire". The fire bell is something else: a button of its own.</summary>
        public bool Alarmed { get; private set; }
        public bool BellRung { get; private set; }
        public bool PickedUp { get; private set; }
        public bool GaugeChecked { get; private set; }
        public bool PinPulled { get; private set; }
        public bool SprayStarted { get; private set; }
        public bool Spraying { get; private set; }
        public bool Spread { get; private set; }
        public bool LeftRoom { get; private set; }
        public bool Called { get; private set; }
        public bool Reported { get; private set; }

        /// <summary>0 = out, 100 = full strength.</summary>
        public float FireHealth { get; private set; }
        public float PowderLeft { get; private set; }
        public float WatchSeconds { get; private set; }
        public float MustLeaveSeconds { get; private set; }
        /// <summary>Total time the fire has smouldered or burned strongly; it spreads at spreadSeconds.</summary>
        public float StrongSeconds { get; private set; }

        /// <summary>How close the fire is to spreading, 0..1 (the visuals grow with it).</summary>
        public float SpreadProgress01
        {
            get
            {
                float at = Situation == FireSituation.LargeFire ? rules.largeFireSpreadSeconds : rules.spreadSeconds;
                return at <= 0f ? 1f : Clamp01(StrongSeconds / at);
            }
        }
        /// <summary>Powder is landing where it works.</summary>
        public bool HittingBase => Spraying && Aim == AimZone.Base && FireDistance <= rules.sprayRange;

        public AimZone Aim { get; private set; } = AimZone.Off;
        public float FireDistance { get; private set; }
        public bool Sweeping { get; private set; }

        // Where the powder went (seconds of discharge).
        public float SprayedSeconds { get; private set; }
        public float BaseSeconds { get; private set; }
        public float SweepSeconds { get; private set; }
        public float WastedSeconds { get; private set; }

        public ExtinguisherAction Holding { get; private set; }
        public float HoldSeconds { get; private set; }

        public bool Finished => Phase == ExtinguisherPhase.Finished;
        public bool Escaped { get; private set; }
        public bool Passed { get; private set; }
        public ExtinguisherFail Fail { get; private set; }
        public float Score { get; private set; }
        public int Stars { get; private set; }

        public IReadOnlyList<ExtinguisherGood> Done => done;
        public IReadOnlyList<ExtinguisherMistake> Mistakes => mistakes;
        /// <summary>After a failed run: the steps that were never done.</summary>
        public IReadOnlyList<ExtinguisherGood> Missing => missing;
        public IReadOnlyList<string> WrongNumbers => wrongNumbers;

        public ExtinguisherDrill(DrillTuning tuning, ExtinguisherTuning rules, ExtinguisherLayout layout, FloorPoint start, float phoneHeight,
            FireSituation situation = FireSituation.SmallFire)
        {
            Situation = situation;
            this.tuning = tuning ?? new DrillTuning();
            this.rules = rules ?? new ExtinguisherTuning();
            this.layout = layout ?? throw new ArgumentNullException(nameof(layout));
            Player = start;
            PhoneHeight = phoneHeight;
            FireHealth = this.rules.fireHealth;
            PowderLeft = this.rules.powderSeconds;
            FireDistance = start.DistanceTo(layout.Fire);
        }

        // ---------- State the UI reads ----------

        /// <summary>The first seconds: only a burnt smell, no smoke to see yet.</summary>
        public bool SmellOnly => Phase == ExtinguisherPhase.Smouldering && Elapsed < rules.smokeOnlySeconds * 0.5f;

        /// <summary>What a person in the room would smell or feel now and a phone cannot show. The app says it in words, in both modes.</summary>
        public FireSign Sign
        {
            get
            {
                if (Finished) return FireSign.None;
                if (LeftRoom) return FireSign.BehindDoor;
                if (Phase == ExtinguisherPhase.Smouldering) return SmellOnly ? FireSign.Smell : FireSign.Smoke;
                if (Phase == ExtinguisherPhase.Out) return EmbersLeft ? (outSeconds >= 1f ? FireSign.Embers : FireSign.None) : WatchSeconds >= 1f ? FireSign.Clearing : FireSign.None;
                return Spread || Situation == FireSituation.LargeFire ? FireSign.Heat : FireSign.None;
            }
        }

        public bool FlamesShown => Phase != ExtinguisherPhase.Smouldering;
        public bool FireOut => FireHealth <= 0f;
        /// <summary>True when leaving is the right answer now (also before the app says so, for a large fire).</summary>
        public bool ShouldEscape => !LeftRoom && (Phase == ExtinguisherPhase.MustLeave
            || (Situation == FireSituation.LargeFire && Phase == ExtinguisherPhase.Burning));
        /// <summary>
        /// The fire cannot be put out: ring the fire bell before leaving, so that the whole building leaves.
        /// Not once it has spread, then there is no time left for anything but the door.
        /// </summary>
        public bool NeedsBell => ShouldEscape && !BellRung && !Spread;
        public bool CanRingBell => !Finished && !Searching && !BellRung && !LeftRoom && !FireOut && FlamesShown;
        /// <summary>The extinguisher is in the learner's hands and still of use.</summary>
        public bool HoldsUsableExtinguisher => PickedUp && !LeftRoom && LeaveCause != LeaveCause.NoPressure && LeaveCause != LeaveCause.TooLarge;
        /// <summary>Standing too close to the flames right now.</summary>
        public bool TooCloseNow => FlamesShown && !FireOut && !LeftRoom && FireDistance < rules.tooCloseDistance;
        /// <summary>Already warned: seconds left to step back before the learner is burned; negative while there is no danger.</summary>
        public float BurnCountdown => TooCloseNow && closeSeconds > rules.tooCloseSeconds ? Math.Max(0f, rules.tooCloseFailSeconds - closeSeconds) : -1f;
        /// <summary>The way out is behind the learner, as seen from the fire.</summary>
        public bool DoorIsBehind => DoorBehind();
        public float FireStrength01 => rules.fireHealth <= 0f ? 0f : Clamp01(FireHealth / rules.fireHealth);
        public float Powder01 => rules.powderSeconds <= 0f ? 0f : Clamp01(PowderLeft / rules.powderSeconds);
        public float Watch01 => rules.watchSeconds <= 0f ? 1f : Clamp01(WatchSeconds / rules.watchSeconds);

        public bool NearExtinguisher => Player.DistanceTo(layout.Extinguisher) <= rules.extinguisherReach;
        public bool NearDoor => Player.DistanceTo(layout.Door) <= rules.doorReach;

        /// <summary>
        /// Set by the caller: the learner has had the smoke or the flames in the camera. Until then the app points towards the fire
        /// (AR has no smell to follow) and offers nothing else: nobody shouts "fire", takes the extinguisher or leaves over a fire not found yet.
        /// </summary>
        public bool FireSeen { get; set; } = true;
        /// <summary>Still looking for the fire. Ends by itself once it has spread and the only thing left is to get out.</summary>
        public bool Searching => !Finished && !FireSeen && !LeftRoom && Phase != ExtinguisherPhase.MustLeave;
        public bool CanRaiseAlarm => !Finished && !Alarmed && !Searching;
        /// <summary>Set by the caller every frame: the phone's camera has the extinguisher in view. Nobody grabs what they do not look at.</summary>
        public bool FacingExtinguisher { get; set; } = true;
        public bool CanPickUp => !Finished && !Searching && !PickedUp && NearExtinguisher && FacingExtinguisher && Phase != ExtinguisherPhase.MustLeave && !FireOut;
        public bool CanCheckGauge => !Finished && PickedUp && !GaugeChecked && !ShouldEscape && !LeftRoom;
        public bool CanPullPin => !Finished && PickedUp && GaugeChecked && !PinPulled && !ShouldEscape && !LeftRoom;
        public bool CanSpray => !Finished && PinPulled && PowderLeft > 0f && HoldsUsableExtinguisher;
        public bool CanLeave => !Finished && !Searching && NearDoor && !LeftRoom && !FireOut;
        public bool CanCall => !Finished && LeftRoom && !Called;
        public bool CanReport => !Finished && Phase == ExtinguisherPhase.Out;

        public float HoldProgress
        {
            get
            {
                float need = HoldDuration(Holding);
                return need <= 0f ? 0f : Math.Min(1f, HoldSeconds / need);
            }
        }

        /// <summary>Crosshair hint while holding the extinguisher.</summary>
        public AimFeedback Feedback
        {
            get
            {
                if (Aim == AimZone.Off) return AimFeedback.PointAtFire;
                if (FireDistance > rules.sprayRange) return AimFeedback.MoveCloser;
                if (FireDistance < rules.tooCloseDistance) return AimFeedback.StepBack;
                if (Aim == AimZone.Flames || Aim == AimZone.High) return AimFeedback.AimLower;
                if (Aim == AimZone.Low) return AimFeedback.AimHigher;
                return AimFeedback.Good;
            }
        }

        /// <summary>True when spraying at the base but holding still (show the ↔ hint).</summary>
        public bool ShouldSweep => Spraying && Aim == AimZone.Base && !Sweeping;

        public ExtinguisherStep NextStep
        {
            get
            {
                if (ShouldEscape && !Alarmed && Phase == ExtinguisherPhase.Burning) return ExtinguisherStep.RaiseAlarm;
                if (ShouldEscape || (LeftRoom && !Called))
                {
                    if (LeftRoom) return ExtinguisherStep.Call;
                    if (NeedsBell) return ExtinguisherStep.RingBell;
                    return NearDoor ? ExtinguisherStep.LeaveRoom : ExtinguisherStep.GoToDoor;
                }
                if (EmbersLeft && PowderLeft > 0f) return ExtinguisherStep.CoolEmbers;
                if (Phase == ExtinguisherPhase.Out) return WatchSeconds < rules.watchSeconds ? ExtinguisherStep.Watch : ExtinguisherStep.Report;
                if (!Alarmed) return ExtinguisherStep.RaiseAlarm;
                if (!PickedUp) return ExtinguisherStep.GetExtinguisher;
                if (!GaugeChecked) return ExtinguisherStep.CheckGauge;
                if (!PinPulled) return ExtinguisherStep.PullPin;
                if (Feedback != AimFeedback.Good) return ExtinguisherStep.Aim;
                if (!Spraying) return ExtinguisherStep.Squeeze;
                return ExtinguisherStep.Sweep;
            }
        }

        /// <summary>Where the guide arrow points: the extinguisher until picked up, the door when the learner must leave, else the fire.</summary>
        public FloorPoint GuideTarget
        {
            get
            {
                if (Searching) return layout.Fire;
                if (ShouldEscape) return layout.Door;
                if (!PickedUp && !FireOut) return layout.Extinguisher;
                return layout.Fire;
            }
        }

        // ---------- Aim geometry ----------

        /// <summary>Sorts where a ray from the phone goes relative to the fire (a vertical cylinder standing on the floor).</summary>
        public static AimZone ClassifyAim(FloorPoint phone, float height, AimDirection dir, FloorPoint fire, ExtinguisherTuning t)
        {
            float px = phone.X - fire.X;
            float pz = phone.Z - fire.Z;
            float dd = dir.X * dir.X + dir.Z * dir.Z;
            float reach = t.fireRadius + t.aimMargin;
            if (dd < 1e-6f) return AimZone.Off;

            // Closest approach to the fire's vertical axis, in units of dir.
            float s = -(px * dir.X + pz * dir.Z) / dd;
            if (s <= 0f) return AimZone.Off;

            // Does the ray reach the floor first?
            if (dir.Y < 0f)
            {
                float sFloor = -height / dir.Y;
                if (sFloor < s)
                {
                    float fx = px + sFloor * dir.X;
                    float fz = pz + sFloor * dir.Z;
                    float floorDistance = (float)Math.Sqrt(fx * fx + fz * fz);
                    if (floorDistance <= reach + t.floorSkirt) return AimZone.Base;
                    float side = (float)Math.Sqrt(Sq(px + s * dir.X) + Sq(pz + s * dir.Z));
                    return side <= reach ? AimZone.Low : AimZone.Off;
                }
            }

            float mx = px + s * dir.X;
            float mz = pz + s * dir.Z;
            float miss = (float)Math.Sqrt(mx * mx + mz * mz);
            if (miss > reach) return AimZone.Off;

            float y = height + s * dir.Y;
            if (y <= t.baseHeight) return AimZone.Base;
            if (y <= t.flameTop) return AimZone.Flames;
            return AimZone.High;
        }

        // ---------- Per-frame update ----------

        /// <param name="deltaSeconds">Frame time.</param>
        /// <param name="player">Learner's position on the floor.</param>
        /// <param name="phoneHeight">Phone height above the floor (m).</param>
        /// <param name="aim">Camera forward direction.</param>
        /// <param name="tracking">False while AR tracking is lost: the clock and the fire pause.</param>
        public void Tick(float deltaSeconds, FloorPoint player, float phoneHeight, AimDirection aim, bool tracking = true)
        {
            if (Finished || !tracking || deltaSeconds <= 0f) return;

            Elapsed += deltaSeconds;
            Player = player;
            PhoneHeight = phoneHeight;
            FireDistance = player.DistanceTo(layout.Fire);
            Aim = ClassifyAim(player, phoneHeight, aim, layout.Fire, rules);
            UpdateSweep(aim, deltaSeconds);

            // The flames wait until the smoke has been found, and a moment longer; but not for ever.
            if (FireSeen) seenSeconds += deltaSeconds;
            if (Phase == ExtinguisherPhase.Smouldering && Elapsed >= rules.smokeOnlySeconds
                && (seenSeconds >= rules.flamesAfterSeenSeconds || Elapsed >= rules.smokeMaxSeconds))
            {
                Phase = ExtinguisherPhase.Burning;
                Raise(ExtinguisherEvent.FlamesShown);
                // Already holding the extinguisher when the fire turns out to be large: no mistake, but put it down and go.
                if (Situation == FireSituation.LargeFire && PickedUp) EnterMustLeave(ExtinguisherEvent.FireTooLarge, LeaveCause.TooLarge);
            }

            TickHold(deltaSeconds);
            if (Finished) return;

            TickSpray(deltaSeconds);
            TickTooClose(deltaSeconds);
            if (Finished) return;

            if (Phase == ExtinguisherPhase.Out)
            {
                bool looking = Aim != AimZone.Off && Aim != AimZone.High;
                // Watching counts once nothing glows any more.
                if (looking && !EmbersLeft && WatchSeconds < rules.watchSeconds)
                {
                    WatchSeconds = Math.Min(rules.watchSeconds, WatchSeconds + deltaSeconds);
                    if (WatchSeconds >= rules.watchSeconds) Raise(ExtinguisherEvent.WatchDone);
                }
            }

            if (EmbersLeft)
            {
                // Runs whether or not the learner looks: turning away is how a flare-up gets missed.
                outSeconds += deltaSeconds;
                if (outSeconds >= rules.reigniteAfterSeconds) Reignite();
            }
            else if (Reignited && ReactionSeconds < 0f && Phase == ExtinguisherPhase.Burning)
            {
                reigniteSeconds += deltaSeconds;
                if (Spraying && Aim == AimZone.Base && FireDistance <= rules.sprayRange) ReactionSeconds = reigniteSeconds;
                else if (reigniteSeconds > rules.reigniteReactSeconds && !mistakes.Contains(ExtinguisherMistake.SlowToReact))
                {
                    mistakes.Add(ExtinguisherMistake.SlowToReact);
                    Raise(ExtinguisherEvent.SlowReaction);
                }
            }

            bool strong = (Phase == ExtinguisherPhase.Smouldering && FireSeen)
                || (Phase == ExtinguisherPhase.Burning && FireHealth >= rules.spreadStrength01 * rules.fireHealth);
            if (strong) StrongSeconds += deltaSeconds;
            float spreadAt = Situation == FireSituation.LargeFire ? rules.largeFireSpreadSeconds : rules.spreadSeconds;
            if (Phase == ExtinguisherPhase.Burning && StrongSeconds >= spreadAt && !LeftRoom)
            {
                Spread = true;
                // A large fire should have been left alone well before it spread.
                if (Situation == FireSituation.LargeFire) mistakes.Add(ExtinguisherMistake.SlowToLeave);
                EnterMustLeave(ExtinguisherEvent.FireSpread, LeaveCause.Spread);
            }

            if (Phase == ExtinguisherPhase.MustLeave && !LeftRoom)
            {
                MustLeaveSeconds += deltaSeconds;
                if (Spread && MustLeaveSeconds > rules.leaveAfterSpreadSeconds)
                {
                    FailWith(ExtinguisherFail.StayedAfterSpread);
                    return;
                }
            }

            if (Elapsed >= rules.timeoutSeconds) FailWith(ExtinguisherFail.TimeUp);
        }

        void Reignite()
        {
            Reignited = true;
            FireHealth = rules.fireHealth * rules.reigniteStrength01;
            WatchSeconds = 0f;
            Phase = ExtinguisherPhase.Burning;
            Raise(ExtinguisherEvent.Reignited);
            // Nothing left to put it out with: the only answer is to leave.
            if (PowderLeft <= 0f) EnterMustLeave(ExtinguisherEvent.OutOfPowder, LeaveCause.OutOfPowder);
        }

        // ---------- Learner actions ----------

        public bool RaiseAlarm()
        {
            if (!CanRaiseAlarm) return false;
            Alarmed = true;
            if (!PickedUp) done.Add(ExtinguisherGood.RaisedAlarm);
            Raise(ExtinguisherEvent.Alarmed);
            return true;
        }

        /// <summary>The fire bell button.</summary>
        public bool RingBell()
        {
            if (!CanRingBell) return false;
            BellRung = true;
            done.Add(ExtinguisherGood.RangBell);
            Raise(ExtinguisherEvent.BellRung);
            return true;
        }

        /// <summary>Starts holding an action. Returns false when it is not available here.</summary>
        public bool StartHold(ExtinguisherAction action)
        {
            if (!IsAvailable(action)) return false;
            Holding = action;
            HoldSeconds = 0f;
            return true;
        }

        public void StopHold()
        {
            Holding = ExtinguisherAction.None;
            HoldSeconds = 0f;
        }

        /// <summary>The learner reads the zoomed gauge and answers. Returns true for the right answer.</summary>
        public bool CheckGauge(bool saysGreen)
        {
            if (!CanCheckGauge) return false;
            if (saysGreen == GaugeIsGreen)
            {
                GaugeChecked = true;
                done.Add(ExtinguisherGood.CheckedGauge);
                if (GaugeIsGreen) Raise(ExtinguisherEvent.GaugeOk);
                else EnterMustLeave(ExtinguisherEvent.GaugeRed, LeaveCause.NoPressure);
                return true;
            }
            GaugeMisreads++;
            Raise(ExtinguisherEvent.GaugeWrong);
            return false;
        }

        /// <summary>
        /// How far a finger drag (dx, dy) pulls the pin whose way out is (outX, outY) on the screen; <paramref name="full"/> is a complete pull.
        /// Only movement along the way out counts, and going sideways takes some of it back: about 30 degrees off is still easy,
        /// 70 degrees or more, or pushing it in, does nothing.
        /// </summary>
        public static float PinSwipe01(float dx, float dy, float outX, float outY, float full)
        {
            float len = (float)Math.Sqrt(outX * outX + outY * outY);
            if (len < 1e-4f || full <= 0f) return 0f;
            float along = (dx * outX + dy * outY) / len;
            float side = Math.Abs(dx * outY - dy * outX) / len;
            return Clamp01((along - 0.35f * side) / full);
        }

        public bool PullPin()
        {
            if (!CanPullPin) return false;
            PinPulled = true;
            done.Add(ExtinguisherGood.PulledPin);
            Raise(ExtinguisherEvent.PinPulled);
            return true;
        }

        /// <summary>Trigger (squeeze) button state, every frame or on change. With the pin still in, nothing comes out.</summary>
        public void SetTrigger(bool down)
        {
            if (Finished) down = false;
            if (down && !triggerDown && PickedUp && !PinPulled)
            {
                if (!mistakes.Contains(ExtinguisherMistake.TriggerWithPin)) mistakes.Add(ExtinguisherMistake.TriggerWithPin);
                Raise(ExtinguisherEvent.TriggerLocked);
            }
            triggerDown = down;
            if (down) return;
            triggerSpent = false;
            SetSpraying(false);
        }

        /// <summary>"Report to security" after the fire is out.</summary>
        public bool Report()
        {
            if (!CanReport) return false;
            if (EmbersLeft)
            {
                // Walked away from embers: the fire comes back with nobody there.
                mistakes.Add(ExtinguisherMistake.NotWatched);
                FailWith(ExtinguisherFail.LeftEmbers);
                return true;
            }
            if (WatchSeconds < rules.watchSeconds) mistakes.Add(ExtinguisherMistake.NotWatched);
            else done.Add(ExtinguisherGood.Watched);
            Reported = true;
            Raise(ExtinguisherEvent.Reported);
            Complete(false);
            return true;
        }

        /// <summary>Dials a number after leaving the room. Only the emergency number counts.</summary>
        public bool Dial(string number)
        {
            if (!CanCall) return false;
            string n = (number ?? string.Empty).Trim();
            if (n == rules.emergencyNumber)
            {
                Called = true;
                done.Add(ExtinguisherGood.Called114);
                Raise(ExtinguisherEvent.Called);
                Complete(true);
                return true;
            }
            mistakes.Add(ExtinguisherMistake.WrongNumber);
            wrongNumbers.Add(n);
            Raise(ExtinguisherEvent.WrongNumber);
            return false;
        }

        // ---------- Internals ----------

        float HoldDuration(ExtinguisherAction action)
        {
            switch (action)
            {
                case ExtinguisherAction.PickUp: return rules.pickupHoldSeconds;
                case ExtinguisherAction.LeaveRoom: return rules.leaveHoldSeconds;
                default: return 0f;
            }
        }

        bool IsAvailable(ExtinguisherAction action)
        {
            switch (action)
            {
                case ExtinguisherAction.PickUp: return CanPickUp;
                case ExtinguisherAction.LeaveRoom: return CanLeave;
                default: return false;
            }
        }

        void TickHold(float deltaSeconds)
        {
            if (Holding == ExtinguisherAction.None) return;
            if (!IsAvailable(Holding))
            {
                StopHold();
                return;
            }
            HoldSeconds += deltaSeconds;
            if (HoldSeconds < HoldDuration(Holding)) return;

            ExtinguisherAction finished = Holding;
            StopHold();
            if (finished == ExtinguisherAction.PickUp)
            {
                PickedUp = true;
                if (!Alarmed) mistakes.Add(ExtinguisherMistake.NoAlarm);
                Raise(ExtinguisherEvent.PickedUp);
                if (Situation == FireSituation.LargeFire && Phase == ExtinguisherPhase.Burning)
                {
                    mistakes.Add(ExtinguisherMistake.FoughtLargeFire);
                    EnterMustLeave(ExtinguisherEvent.FireTooLarge, LeaveCause.TooLarge);
                }
            }
            else if (finished == ExtinguisherAction.LeaveRoom)
            {
                LeftRoom = true;
                SetSpraying(false);
                done.Add(ExtinguisherGood.LeftAndClosedDoor);
                Raise(ExtinguisherEvent.LeftRoom);
            }
        }

        void TickSpray(float deltaSeconds)
        {
            bool wantSpray = triggerDown && !triggerSpent && CanSpray && !LeftRoom;
            if (wantSpray && !SprayStarted)
            {
                SprayStarted = true;
                if (!DoorBehind())
                {
                    mistakes.Add(ExtinguisherMistake.WrongSide);
                    Raise(ExtinguisherEvent.WrongSideMistake);
                }
            }
            SetSpraying(wantSpray);

            if (Spraying)
            {
                float step = Math.Min(deltaSeconds, PowderLeft);
                PowderLeft -= step;
                SprayedSeconds += step;

                bool burning = Phase == ExtinguisherPhase.Burning || Phase == ExtinguisherPhase.MustLeave;
                bool onBase = Aim == AimZone.Base && FireDistance <= rules.sprayRange;
                if (onBase)
                {
                    BaseSeconds += step;
                    if (Sweeping) SweepSeconds += step;
                }
                else
                {
                    WastedSeconds += step;
                }

                bool onFlames = Aim == AimZone.Flames && FireDistance <= rules.sprayRange && rules.damageFlames > 0f;
                if (burning && (onBase || onFlames) && FireHealth > 0f)
                {
                    float rate = onBase ? (Sweeping ? rules.damageSweepingBase : rules.damageStillBase) : rules.damageFlames;
                    FireHealth = Math.Max(0f, FireHealth - rate * step);
                    if (FireHealth <= 0f)
                    {
                        Phase = ExtinguisherPhase.Out;
                        triggerSpent = true;
                        SetSpraying(false);
                        if (!done.Contains(ExtinguisherGood.Extinguished)) done.Add(ExtinguisherGood.Extinguished);
                        if (Reignited) done.Add(ExtinguisherGood.HandledReignition);
                        Raise(ExtinguisherEvent.Extinguished);
                        return;
                    }
                }

                if (EmbersLeft && onBase)
                {
                    emberSeconds += step;
                    if (emberSeconds >= rules.emberCoolSeconds)
                    {
                        EmbersCooled = true;
                        WatchSeconds = 0f;
                        done.Add(ExtinguisherGood.CooledEmbers);
                        Raise(ExtinguisherEvent.EmbersOut);
                    }
                }

                if (PowderLeft <= 0f)
                {
                    SetSpraying(false);
                    if (!FireOut && Phase == ExtinguisherPhase.Burning) EnterMustLeave(ExtinguisherEvent.OutOfPowder, LeaveCause.OutOfPowder);
                }
            }
            else if (SprayStarted && !FireOut && Phase != ExtinguisherPhase.Smouldering && FireHealth < rules.fireHealth)
            {
                FireHealth = Math.Min(rules.fireHealth, FireHealth + rules.regrowPerSecond * deltaSeconds);
            }
        }

        void TickTooClose(float deltaSeconds)
        {
            if (!TooCloseNow)
            {
                closeSeconds = 0f;
                return;
            }
            closeSeconds += deltaSeconds;
            if (closeSeconds > rules.tooCloseSeconds && !mistakes.Contains(ExtinguisherMistake.TooClose))
            {
                mistakes.Add(ExtinguisherMistake.TooClose);
                Raise(ExtinguisherEvent.TooCloseMistake);
            }
            if (closeSeconds >= rules.tooCloseFailSeconds) FailWith(ExtinguisherFail.Burned);
        }

        void UpdateSweep(AimDirection aim, float deltaSeconds)
        {
            if (aim.X * aim.X + aim.Z * aim.Z < 1e-6f) return;
            float yaw = (float)(Math.Atan2(aim.X, aim.Z) * 180.0 / Math.PI);
            if (hasYaw)
            {
                float d = yaw - lastYaw;
                while (d > 180f) d -= 360f;
                while (d < -180f) d += 360f;
                if (Math.Abs(d) / deltaSeconds >= rules.sweepMinDegreesPerSecond) lastTurnTime = Elapsed;
            }
            hasYaw = true;
            lastYaw = yaw;
            Sweeping = Elapsed - lastTurnTime <= rules.sweepIdleSeconds;
        }

        void SetSpraying(bool on)
        {
            if (on == Spraying) return;
            Spraying = on;
            Raise(on ? ExtinguisherEvent.SprayStarted : ExtinguisherEvent.SprayStopped);
        }

        bool DoorBehind()
        {
            float fx = layout.Fire.X - Player.X, fz = layout.Fire.Z - Player.Z;
            float dx = layout.Door.X - Player.X, dz = layout.Door.Z - Player.Z;
            float lf = (float)Math.Sqrt(fx * fx + fz * fz), ld = (float)Math.Sqrt(dx * dx + dz * dz);
            if (lf < 1e-4f || ld < 1e-4f) return true;
            float cos = (fx * dx + fz * dz) / (lf * ld);
            return cos <= (float)Math.Cos(rules.doorBehindMinAngle * Math.PI / 180.0) + 1e-4f;
        }

        void EnterMustLeave(ExtinguisherEvent reason, LeaveCause cause)
        {
            LeaveCause = cause;
            Phase = ExtinguisherPhase.MustLeave;
            MustLeaveSeconds = 0f;
            SetSpraying(false);
            Raise(reason);
        }

        void ScorePowder()
        {
            if (SprayedSeconds <= 0f) return;
            if (WastedSeconds / SprayedSeconds > rules.maxWastedShare) mistakes.Add(ExtinguisherMistake.WastedPowder);
            else done.Add(ExtinguisherGood.AimedAtBase);
            if (BaseSeconds > 0f && SweepSeconds / BaseSeconds >= 0.5f) done.Add(ExtinguisherGood.Swept);
        }

        float RawScore()
        {
            return DrillRules.Score(0, mistakes.Count, Elapsed, rules.timeGraceSeconds,
                tuning.scoreBase, tuning.hazardPenalty, tuning.wrongActionPenalty, tuning.timePenaltyPerSecond);
        }

        /// <summary>The steps a full run of this situation needs, in order.</summary>
        static ExtinguisherGood[] StepsFor(FireSituation situation)
        {
            switch (situation)
            {
                case FireSituation.LowPressure:
                    return new[] { ExtinguisherGood.RaisedAlarm, ExtinguisherGood.CheckedGauge, ExtinguisherGood.RangBell, ExtinguisherGood.LeftAndClosedDoor, ExtinguisherGood.Called114 };
                case FireSituation.LargeFire:
                    return new[] { ExtinguisherGood.RaisedAlarm, ExtinguisherGood.RangBell, ExtinguisherGood.LeftAndClosedDoor, ExtinguisherGood.Called114 };
                default:
                    return new[] { ExtinguisherGood.RaisedAlarm, ExtinguisherGood.CheckedGauge, ExtinguisherGood.PulledPin, ExtinguisherGood.AimedAtBase, ExtinguisherGood.Extinguished, ExtinguisherGood.Watched };
            }
        }

        /// <summary>A failed run earns points only for the steps done right, and always stays below the pass score.</summary>
        float FailedScore()
        {
            var steps = StepsFor(Situation);
            int right = 0;
            foreach (var s in steps)
            {
                if (done.Contains(s)) right++;
                else missing.Add(s);
            }
            float score = tuning.scoreBase * right / steps.Length - tuning.wrongActionPenalty * mistakes.Count;
            return Math.Max(0f, Math.Min(tuning.passScore - 1f, score));
        }

        void Complete(bool escaped)
        {
            SetSpraying(false);
            StopHold();
            ScorePowder();
            if (!Alarmed && !mistakes.Contains(ExtinguisherMistake.NoAlarm)) mistakes.Add(ExtinguisherMistake.NoAlarm);
            if (escaped && !BellRung && !Spread) mistakes.Add(ExtinguisherMistake.NoBell);
            Escaped = escaped;
            Phase = ExtinguisherPhase.Finished;
            Score = RawScore();
            // Leaving is the full answer when the fire was too large or the extinguisher was empty; otherwise it could have been put out.
            bool rightToLeave = escaped && (Situation == FireSituation.LargeFire || LeaveCause == LeaveCause.NoPressure);
            if (escaped && !rightToLeave) Score = Math.Min(Score, rules.escapeMaxScore);
            if (rightToLeave && !mistakes.Contains(ExtinguisherMistake.FoughtLargeFire) && !mistakes.Contains(ExtinguisherMistake.SlowToLeave))
                done.Add(ExtinguisherGood.RightDecision);
            Passed = Score >= tuning.passScore;
            Stars = DrillRules.Stars(Score, Passed, tuning.star3Score, tuning.star2Score, tuning.star1Score);
        }

        void FailWith(ExtinguisherFail reason)
        {
            SetSpraying(false);
            StopHold();
            ScorePowder();
            Phase = ExtinguisherPhase.Finished;
            Passed = false;
            Fail = reason;
            Score = FailedScore();
            Stars = 0;
            Raise(ExtinguisherEvent.Failed);
        }

        void Raise(ExtinguisherEvent e)
        {
            Changed?.Invoke(e);
        }

        static float Sq(float v) => v * v;
        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
