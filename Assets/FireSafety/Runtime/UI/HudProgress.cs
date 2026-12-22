namespace FireSafety
{
    /// <summary>What a colour means on the HUD (design rule: colours keep one meaning everywhere).</summary>
    public enum HudTone
    {
        Info,     // blue: information, guidance
        Safe,     // green: safe action
        Warn,     // amber: warning, hint
        Danger,   // red: dangerous action (open door, climb out)
        Neutral   // grey: ordinary button such as Exit
    }

    /// <summary>Progress dots for the top bar: how many steps are done, how many there are, and the name of the next one.</summary>
    public readonly struct HudSteps
    {
        public readonly int Done;
        public readonly int Total;
        public readonly string Current;

        public HudSteps(int done, int total, string current)
        {
            Done = done;
            Total = total;
            Current = current;
        }
    }

    /// <summary>Maps each drill's state to the progress dots and the hint tone. No scene access, so it is unit tested.</summary>
    public static class HudProgress
    {
        static readonly string[] BlockedExitNames =
        {
            "Thử cửa", "Chèn khe cửa", "Đóng cửa sổ hành lang", "Ra hiệu", "Gọi 114", "Chờ cứu hộ"
        };

        /// <summary>Six steps of the blocked-exit drill; ticks follow what the learner has done, in any order.</summary>
        public static HudSteps BlockedExit(BlockedExitDrill d)
        {
            bool[] done =
            {
                d.DoorTested,
                d.DoorSealed,
                d.OpenCorridorWindows == 0,
                d.Signaled,
                d.Called,
                d.Finished && d.Passed
            };
            int count = 0;
            int next = -1;
            for (int i = 0; i < done.Length; i++)
            {
                if (done[i]) count++;
                else if (next < 0) next = i;
            }
            return new HudSteps(count, done.Length, next >= 0 ? BlockedExitNames[next] : string.Empty);
        }

        /// <summary>
        /// Extinguisher drill: the put-out path has 7 steps (alarm, extinguisher, gauge, pin, spray, watch, report).
        /// With reveal false (test mode) a large fire does not give itself away through the dots.
        /// Once the learner must leave, the dots switch to the escape path (shout, bell, door, leave, call 114).
        /// </summary>
        public static HudSteps Extinguisher(ExtinguisherDrill d, bool reveal = true)
        {
            if (d.Phase == ExtinguisherPhase.MustLeave || d.LeftRoom || d.Escaped || (reveal && d.ShouldEscape))
            {
                bool[] esc = { d.Alarmed, d.BellRung || d.Spread, d.NearDoor || d.LeftRoom, d.LeftRoom, d.Called };
                return Count(esc, VNExtinguisher.Step(d.NextStep));
            }
            bool[] steps =
            {
                d.Alarmed,
                d.PickedUp,
                d.GaugeChecked,
                d.PinPulled,
                d.FireOut,
                d.Watch01 >= 1f || d.Reported,
                d.Reported
            };
            return Count(steps, VNExtinguisher.Step(d.NextStep));
        }

        static HudSteps Count(bool[] steps, string current)
        {
            int n = 0;
            foreach (bool b in steps) if (b) n++;
            return new HudSteps(n, steps.Length, current);
        }

        /// <summary>Tone of the extinguisher hint: red when the learner must leave, amber for a correction, blue otherwise.</summary>
        public static HudTone ExtinguisherHintTone(ExtinguisherDrill d)
        {
            if (d.ShouldEscape) return HudTone.Danger;
            if (d.EmbersLeft) return HudTone.Warn;
            if (d.Phase == ExtinguisherPhase.Out) return HudTone.Safe;
            if (d.ShouldSweep) return HudTone.Warn;
            if (!d.Alarmed && d.FlamesShown) return HudTone.Warn;
            return HudTone.Info;
        }

        /// <summary>Meter tone: green above half, amber above a fifth, red below.</summary>
        public static HudTone Level(float value01)
        {
            if (value01 > 0.5f) return HudTone.Safe;
            if (value01 > 0.2f) return HudTone.Warn;
            return HudTone.Danger;
        }

        /// <summary>Fire meter reads the other way round: a strong fire is bad.</summary>
        public static HudTone FireLevel(float strength01)
        {
            return Level(1f - strength01);
        }
    }
}
