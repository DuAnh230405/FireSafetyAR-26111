using System;

namespace FireSafety
{
    /// <summary>
    /// Numbers for the "only exit blocked" scenario (fire in the corridor blocks the room's only door).
    /// Lives inside its ScenarioDefinition in scenario_data.json; the defaults below are used for missing keys.
    /// Score, air and timeout use the shared DrillTuning.
    /// </summary>
    [Serializable]
    public class BlockedExitTuning
    {
        // Opening classification (metres above the floor).
        public float doorMaxBottom = 0.1f;
        public float doorMinHeight = 1.8f;
        public float windowMinBottom = 0.5f;

        // When the fire behind the door shows itself.
        public float revealSeconds = 8f;
        public float revealDistance = 1.5f;

        // How close the learner must stand to use an opening (horizontal metres).
        public float doorReach = 0.8f;
        public float corridorWindowReach = 0.8f;
        public float outsideWindowReach = 0.9f;
        public float standOffWall = 0.5f;

        // Hold-to-act durations (seconds).
        public float testHoldSeconds = 2f;
        public float sealHoldSeconds = 3f;
        public float closeWindowHoldSeconds = 1.5f;
        public float signalHoldSeconds = 3f;
        public float rescueWaitSeconds = 5f;

        // Smoke layer inside the room: height factor of H goes from start to end as progress goes 0 -> 1.
        // Progress grows by (sum of open leaks) / smokeLeakSeconds per second.
        public float smokeStartFactor = 1.0f;
        public float smokeEndFactor = 0.6f;
        public float smokeLeakSeconds = 60f;
        public float leakDoorOpenGap = 0.5f;
        public float leakDoorSealed = 0.12f;
        public float leakPerCorridorWindow = 0.12f;

        public string emergencyNumber = "114";

        // Door handle (marked by a tap on the door; the tap ray meets the door's plane).
        public float handleMinHeight = 0.6f;
        public float handleMaxHeight = 1.5f;
        public float defaultHandleHeight = 1.0f;
        public float defaultHandleSide = 0.35f;

        // AR: hide virtual fire behind real walls using LiDAR depth (fire stays visible through glass). Off by default.
        public bool useOcclusion = false;
    }
}
