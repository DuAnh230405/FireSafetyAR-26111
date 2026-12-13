using UnityEngine;

namespace FireSafety
{
    /// <summary>Pure drill formulas (no scene access) so they can be unit tested.</summary>
    public static class DrillRules
    {
        public static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>S = max(0, S0 - a*nh - b*nw - c*max(0, t - t0)).</summary>
        public static float Score(
            int hazardContacts,
            int wrongActions,
            float elapsedSeconds,
            float graceSeconds,
            float baseScore,
            float hazardPenalty,
            float wrongActionPenalty,
            float timePenaltyPerSecond)
        {
            float lateSeconds = Mathf.Max(0f, elapsedSeconds - graceSeconds);
            float score = baseScore
                - hazardPenalty * hazardContacts
                - wrongActionPenalty * wrongActions
                - timePenaltyPerSecond * lateSeconds;
            return Mathf.Max(0f, score);
        }

        public static float Score(int hazardContacts, int wrongActions, float elapsedSeconds, DrillTuning t)
        {
            return Score(hazardContacts, wrongActions, elapsedSeconds, t.timeGraceSeconds,
                t.scoreBase, t.hazardPenalty, t.wrongActionPenalty, t.timePenaltyPerSecond);
        }

        public static int Stars(float score, bool passed, float star3, float star2, float star1)
        {
            if (!passed) return 0;
            if (score >= star3) return 3;
            if (score >= star2) return 2;
            if (score >= star1) return 1;
            return 0;
        }

        /// <summary>PASS = no fail event, went through Door B, held at the assembly point, and score at least the pass score.</summary>
        public static bool IsPass(bool failed, bool reachedDoorB, bool reachedAssembly, float score, float passScore)
        {
            return !failed && reachedDoorB && reachedAssembly && score >= passScore;
        }

        /// <summary>Smoke layer height as a factor of standing height, moving linearly from start to end over the descent time.</summary>
        public static float SmokeHeightFactor(float seconds, float startFactor, float endFactor, float descentSeconds)
        {
            if (descentSeconds <= 0f) return endFactor;
            return Mathf.Lerp(startFactor, endFactor, Mathf.Clamp01(seconds / descentSeconds));
        }

        public static float FireRadius(float seconds, float startRadius, float endRadius, float spreadSeconds)
        {
            if (spreadSeconds <= 0f) return endRadius;
            return Mathf.Lerp(startRadius, endRadius, Mathf.Clamp01(seconds / spreadSeconds));
        }

        public static float RadiusScale(float roomLength, float referenceLength, float minScale, float maxScale)
        {
            if (referenceLength <= 0f) return 1f;
            return Mathf.Clamp(roomLength / referenceLength, minScale, maxScale);
        }

        public static bool IsRoomLengthValid(float length, DrillTuning t)
        {
            return length >= t.minRoomLength && length <= t.maxRoomLength;
        }

        public static string FormatClock(int totalSeconds)
        {
            if (totalSeconds < 0) totalSeconds = 0;
            int m = totalSeconds / 60;
            int s = totalSeconds % 60;
            return m.ToString("00") + ":" + s.ToString("00");
        }
    }
}
