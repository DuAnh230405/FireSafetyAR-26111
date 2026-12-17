using System;
using System.Collections.Generic;

namespace FireSafety
{
    public enum OpeningType
    {
        Unknown,
        Door,
        CorridorWindow,
        OutsideWindow
    }

    /// <summary>Sorts a scanned or tapped wall opening by its height above the floor and by which wall it is on.</summary>
    public static class OpeningClassifier
    {
        /// <param name="bottom">Height of the opening's lower edge above the floor (m).</param>
        /// <param name="height">Height of the opening (m).</param>
        /// <param name="sameWallAsDoor">True when the opening is on the wall that holds the room's door (the corridor side).</param>
        public static OpeningType Classify(float bottom, float height, bool sameWallAsDoor, BlockedExitTuning t)
        {
            if (bottom <= t.doorMaxBottom && height >= t.doorMinHeight) return OpeningType.Door;
            if (bottom >= t.windowMinBottom) return sameWallAsDoor ? OpeningType.CorridorWindow : OpeningType.OutsideWindow;
            return OpeningType.Unknown;
        }

        /// <summary>Same rule when only the lower edge was measured (one tap on the AR wall): a lower edge at the floor is a door.</summary>
        public static OpeningType ClassifyByBottom(float bottom, bool sameWallAsDoor, BlockedExitTuning t)
        {
            if (bottom <= t.doorMaxBottom) return OpeningType.Door;
            if (bottom >= t.windowMinBottom) return sameWallAsDoor ? OpeningType.CorridorWindow : OpeningType.OutsideWindow;
            return OpeningType.Unknown;
        }
    }

    /// <summary>A point on the floor, in metres (x = right, z = forward of whatever frame the caller uses).</summary>
    public readonly struct FloorPoint
    {
        public readonly float X;
        public readonly float Z;

        public FloorPoint(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float DistanceTo(FloorPoint other)
        {
            float dx = X - other.X;
            float dz = Z - other.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
    }

    /// <summary>Where the learner stands to use each opening (a point on the floor just inside the room).</summary>
    public sealed class BlockedExitLayout
    {
        public FloorPoint Door;
        public FloorPoint[] CorridorWindows = new FloorPoint[0];
        public FloorPoint[] OutsideWindows = new FloorPoint[0];
    }

    /// <summary>What the guide is pointing at.</summary>
    public enum GuideKind
    {
        Door,
        CorridorWindow,
        OutsideWindow
    }

    public enum BlockedExitAction
    {
        None,
        TestDoor,
        SealDoor,
        CloseWindow,
        Signal
    }

    public enum BlockedExitEvent
    {
        FireRevealed,
        DoorHot,
        DoorSealed,
        WindowClosed,
        AllWindowsClosed,
        Signaled,
        Called,
        WrongNumber,
        Rescued,
        Failed
    }

    public enum BlockedExitFail
    {
        None,
        OpenedHotDoor,
        ClimbedOut,
        SmokeInhalation,
        TimeUp
    }

    public enum BlockedExitGood
    {
        TestedDoor,
        SealedDoor,
        ClosedWindows,
        Signaled,
        Called114,
        WaitedForRescue
    }

    public enum BlockedExitMistake
    {
        WrongNumber,
        DoorNotSealed,
        CorridorWindowOpen
    }

    /// <summary>
    /// Rules of the "only exit blocked" drill, with no scene access so they can be unit tested.
    /// Fire in the corridor blocks the room's only door: the learner must test the door and not open it,
    /// seal the gap, close the corridor-side windows, signal from an outside window, call 114 and wait there.
    /// The caller feeds the learner's floor position and phone height every frame and forwards button presses.
    /// </summary>
    public sealed class BlockedExitDrill
    {
        readonly DrillTuning tuning;
        readonly BlockedExitTuning rules;
        readonly BlockedExitLayout layout;
        readonly AirTank air;
        readonly bool[] windowOpen;
        readonly List<BlockedExitGood> done = new List<BlockedExitGood>();
        readonly List<BlockedExitMistake> mistakes = new List<BlockedExitMistake>();
        readonly List<string> wrongNumbers = new List<string>();

        int holdWindow = -1;

        public event Action<BlockedExitEvent> Changed;

        public float StandingHeight { get; }
        public float Elapsed { get; private set; }
        public FloorPoint Player { get; private set; }
        public float PhoneHeight { get; private set; }

        public bool Revealed { get; private set; }
        public bool DoorTested { get; private set; }
        public bool DoorSealed { get; private set; }
        public bool Signaled { get; private set; }
        public bool Called { get; private set; }

        public bool Finished { get; private set; }
        public bool Passed { get; private set; }
        public BlockedExitFail Fail { get; private set; }
        public float Score { get; private set; }
        public int Stars { get; private set; }

        public BlockedExitAction Holding { get; private set; }
        public float HoldSeconds { get; private set; }
        public float RescueSeconds { get; private set; }

        /// <summary>0 = no smoke yet, 1 = layer at its lowest.</summary>
        public float SmokeProgress { get; private set; }
        public float Air => air.Air;
        public float MinAir => air.MinAir;

        public IReadOnlyList<BlockedExitGood> Done => done;
        public IReadOnlyList<BlockedExitMistake> Mistakes => mistakes;
        public IReadOnlyList<string> WrongNumbers => wrongNumbers;

        public BlockedExitDrill(DrillTuning tuning, BlockedExitTuning rules, BlockedExitLayout layout, float standingHeight, FloorPoint start)
        {
            this.tuning = tuning ?? new DrillTuning();
            this.rules = rules ?? new BlockedExitTuning();
            this.layout = layout ?? throw new ArgumentNullException(nameof(layout));
            StandingHeight = standingHeight;
            Player = start;
            PhoneHeight = standingHeight;
            air = new AirTank(this.tuning.airDepletionSeconds, this.tuning.airRefillRatio);
            windowOpen = new bool[layout.CorridorWindows.Length];
            for (int i = 0; i < windowOpen.Length; i++) windowOpen[i] = true;
        }

        // ---------- State the UI reads ----------

        /// <summary>Smoke layer height above the floor (m).</summary>
        public float SmokeHeight
        {
            get
            {
                float f = rules.smokeStartFactor + (rules.smokeEndFactor - rules.smokeStartFactor) * SmokeProgress;
                return StandingHeight * f;
            }
        }

        /// <summary>True when the phone is above the smoke layer (the learner should crouch).</summary>
        public bool InSmoke => Revealed && PhoneHeight > SmokeHeight;

        public int OpenCorridorWindows
        {
            get
            {
                int n = 0;
                for (int i = 0; i < windowOpen.Length; i++) if (windowOpen[i]) n++;
                return n;
            }
        }

        public bool IsCorridorWindowOpen(int index) => index >= 0 && index < windowOpen.Length && windowOpen[index];

        public bool NearDoor => Player.DistanceTo(layout.Door) <= rules.doorReach;

        /// <summary>Index of the nearest open corridor-side window within reach, or -1.</summary>
        public int NearOpenCorridorWindow
        {
            get
            {
                int best = -1;
                float bestDistance = float.MaxValue;
                for (int i = 0; i < layout.CorridorWindows.Length; i++)
                {
                    if (!windowOpen[i]) continue;
                    float d = Player.DistanceTo(layout.CorridorWindows[i]);
                    if (d <= rules.corridorWindowReach && d < bestDistance)
                    {
                        best = i;
                        bestDistance = d;
                    }
                }
                return best;
            }
        }

        public bool NearOutsideWindow
        {
            get
            {
                for (int i = 0; i < layout.OutsideWindows.Length; i++)
                {
                    if (Player.DistanceTo(layout.OutsideWindows[i]) <= rules.outsideWindowReach) return true;
                }
                return false;
            }
        }

        public bool CanTestDoor => !Finished && NearDoor && !DoorTested;
        public bool CanOpenDoor => !Finished && NearDoor;
        public bool CanSealDoor => !Finished && NearDoor && Revealed && !DoorSealed;
        public bool CanCloseWindow => !Finished && NearOpenCorridorWindow >= 0;
        public bool CanSignal => !Finished && NearOutsideWindow && !Signaled;
        public bool CanClimbOut => !Finished && NearOutsideWindow;
        public bool CanCall => !Finished && Revealed && !Called;

        /// <summary>Progress of the current hold, 0..1.</summary>
        public float HoldProgress
        {
            get
            {
                float need = HoldDuration(Holding);
                return need <= 0f ? 0f : Math.Min(1f, HoldSeconds / need);
            }
        }

        /// <summary>Kind of place the guide points at (same order as GuideTarget).</summary>
        public GuideKind GuideTargetKind
        {
            get
            {
                if (!DoorSealed) return GuideKind.Door;
                if (OpenCorridorWindows > 0) return GuideKind.CorridorWindow;
                return layout.OutsideWindows.Length > 0 ? GuideKind.OutsideWindow : GuideKind.Door;
            }
        }

        /// <summary>True when the learner already stands where the guide points.</summary>
        public bool AtGuideTarget
        {
            get
            {
                switch (GuideTargetKind)
                {
                    case GuideKind.Door: return NearDoor;
                    case GuideKind.CorridorWindow: return NearOpenCorridorWindow >= 0;
                    default: return NearOutsideWindow;
                }
            }
        }

        /// <summary>Where the guide should point: the door until it is sealed, then each open corridor window, then the nearest outside window.</summary>
        public FloorPoint GuideTarget
        {
            get
            {
                if (!DoorSealed) return layout.Door;
                FloorPoint best = default;
                float bestDistance = float.MaxValue;
                for (int i = 0; i < layout.CorridorWindows.Length; i++)
                {
                    if (!windowOpen[i]) continue;
                    float d = Player.DistanceTo(layout.CorridorWindows[i]);
                    if (d < bestDistance)
                    {
                        best = layout.CorridorWindows[i];
                        bestDistance = d;
                    }
                }
                if (bestDistance < float.MaxValue) return best;
                for (int i = 0; i < layout.OutsideWindows.Length; i++)
                {
                    float d = Player.DistanceTo(layout.OutsideWindows[i]);
                    if (d < bestDistance)
                    {
                        best = layout.OutsideWindows[i];
                        bestDistance = d;
                    }
                }
                return bestDistance < float.MaxValue ? best : layout.Door;
            }
        }

        // ---------- Per-frame update ----------

        /// <param name="deltaSeconds">Frame time.</param>
        /// <param name="player">Learner's position on the floor.</param>
        /// <param name="phoneHeight">Phone height above the floor (m).</param>
        /// <param name="tracking">False while AR tracking is lost: the clock, smoke and penalties pause.</param>
        public void Tick(float deltaSeconds, FloorPoint player, float phoneHeight, bool tracking = true)
        {
            if (Finished || !tracking || deltaSeconds <= 0f) return;

            Elapsed += deltaSeconds;
            Player = player;
            PhoneHeight = phoneHeight;

            if (!Revealed && (Elapsed >= rules.revealSeconds || player.DistanceTo(layout.Door) <= rules.revealDistance))
            {
                Revealed = true;
                Raise(BlockedExitEvent.FireRevealed);
            }

            if (Revealed)
            {
                float leak = (DoorSealed ? rules.leakDoorSealed : rules.leakDoorOpenGap) + rules.leakPerCorridorWindow * OpenCorridorWindows;
                float unit = rules.smokeLeakSeconds > 0f ? rules.smokeLeakSeconds : 1f;
                SmokeProgress = Math.Min(1f, SmokeProgress + deltaSeconds * leak / unit);
                air.Tick(InSmoke, deltaSeconds);
                if (air.IsEmpty)
                {
                    FailWith(BlockedExitFail.SmokeInhalation);
                    return;
                }
            }

            TickHold(deltaSeconds);
            if (Finished) return;

            if (Signaled && Called)
            {
                if (NearOutsideWindow)
                {
                    RescueSeconds += deltaSeconds;
                    if (RescueSeconds >= rules.rescueWaitSeconds)
                    {
                        Complete();
                        return;
                    }
                }
                else
                {
                    RescueSeconds = 0f;
                }
            }

            if (Elapsed >= tuning.timeoutSeconds) FailWith(BlockedExitFail.TimeUp);
        }

        // ---------- Learner actions ----------

        /// <summary>Starts holding an action button. Returns false when the action is not available here.</summary>
        public bool StartHold(BlockedExitAction action)
        {
            if (!IsAvailable(action, out int window)) return false;
            Holding = action;
            holdWindow = window;
            HoldSeconds = 0f;
            return true;
        }

        public void StopHold()
        {
            Holding = BlockedExitAction.None;
            holdWindow = -1;
            HoldSeconds = 0f;
        }

        /// <summary>Opening the door with fire behind it ends the drill.</summary>
        public bool OpenDoor()
        {
            if (!CanOpenDoor) return false;
            FailWith(BlockedExitFail.OpenedHotDoor);
            return true;
        }

        /// <summary>Climbing out of a 4th-floor window ends the drill.</summary>
        public bool ClimbOut()
        {
            if (!CanClimbOut) return false;
            FailWith(BlockedExitFail.ClimbedOut);
            return true;
        }

        /// <summary>Dials a number. Only the emergency number counts; any other number is a mistake.</summary>
        public bool Dial(string number)
        {
            if (!CanCall) return false;
            string n = (number ?? string.Empty).Trim();
            if (n == rules.emergencyNumber)
            {
                Called = true;
                done.Add(BlockedExitGood.Called114);
                Raise(BlockedExitEvent.Called);
                return true;
            }
            mistakes.Add(BlockedExitMistake.WrongNumber);
            wrongNumbers.Add(n);
            Raise(BlockedExitEvent.WrongNumber);
            return false;
        }

        // ---------- Internals ----------

        float HoldDuration(BlockedExitAction action)
        {
            switch (action)
            {
                case BlockedExitAction.TestDoor: return rules.testHoldSeconds;
                case BlockedExitAction.SealDoor: return rules.sealHoldSeconds;
                case BlockedExitAction.CloseWindow: return rules.closeWindowHoldSeconds;
                case BlockedExitAction.Signal: return rules.signalHoldSeconds;
                default: return 0f;
            }
        }

        bool IsAvailable(BlockedExitAction action, out int window)
        {
            window = -1;
            switch (action)
            {
                case BlockedExitAction.TestDoor: return CanTestDoor;
                case BlockedExitAction.SealDoor: return CanSealDoor;
                case BlockedExitAction.CloseWindow:
                    window = NearOpenCorridorWindow;
                    return !Finished && window >= 0;
                case BlockedExitAction.Signal: return CanSignal;
                default: return false;
            }
        }

        void TickHold(float deltaSeconds)
        {
            if (Holding == BlockedExitAction.None) return;

            bool stillValid;
            if (Holding == BlockedExitAction.CloseWindow)
            {
                stillValid = holdWindow >= 0 && windowOpen[holdWindow]
                    && Player.DistanceTo(layout.CorridorWindows[holdWindow]) <= rules.corridorWindowReach;
            }
            else
            {
                stillValid = IsAvailable(Holding, out _);
            }
            if (!stillValid)
            {
                StopHold();
                return;
            }

            HoldSeconds += deltaSeconds;
            if (HoldSeconds < HoldDuration(Holding)) return;

            BlockedExitAction finished = Holding;
            int window = holdWindow;
            StopHold();
            switch (finished)
            {
                case BlockedExitAction.TestDoor:
                    DoorTested = true;
                    done.Add(BlockedExitGood.TestedDoor);
                    if (!Revealed)
                    {
                        Revealed = true;
                        Raise(BlockedExitEvent.FireRevealed);
                    }
                    Raise(BlockedExitEvent.DoorHot);
                    break;
                case BlockedExitAction.SealDoor:
                    DoorSealed = true;
                    done.Add(BlockedExitGood.SealedDoor);
                    Raise(BlockedExitEvent.DoorSealed);
                    break;
                case BlockedExitAction.CloseWindow:
                    windowOpen[window] = false;
                    Raise(BlockedExitEvent.WindowClosed);
                    if (OpenCorridorWindows == 0)
                    {
                        done.Add(BlockedExitGood.ClosedWindows);
                        Raise(BlockedExitEvent.AllWindowsClosed);
                    }
                    break;
                case BlockedExitAction.Signal:
                    Signaled = true;
                    done.Add(BlockedExitGood.Signaled);
                    Raise(BlockedExitEvent.Signaled);
                    break;
            }
        }

        void Complete()
        {
            if (!DoorSealed) mistakes.Add(BlockedExitMistake.DoorNotSealed);
            if (OpenCorridorWindows > 0) mistakes.Add(BlockedExitMistake.CorridorWindowOpen);
            done.Add(BlockedExitGood.WaitedForRescue);
            Finished = true;
            StopHold();
            Score = DrillRules.Score(0, mistakes.Count, Elapsed, tuning);
            Passed = Score >= tuning.passScore;
            Stars = DrillRules.Stars(Score, Passed, tuning.star3Score, tuning.star2Score, tuning.star1Score);
            Raise(BlockedExitEvent.Rescued);
        }

        void FailWith(BlockedExitFail reason)
        {
            Finished = true;
            Passed = false;
            Fail = reason;
            StopHold();
            Score = DrillRules.Score(0, mistakes.Count, Elapsed, tuning);
            Stars = 0;
            Raise(BlockedExitEvent.Failed);
        }

        void Raise(BlockedExitEvent e)
        {
            Changed?.Invoke(e);
        }
    }
}
