using System;

namespace FireSafety
{
    /// <summary>
    /// Numbers for the "small fire in the classroom" scenario (put out a bin fire with a 4 kg ABC powder extinguisher,
    /// or leave the room when it cannot be put out). Lives inside its ScenarioDefinition in scenario_data.json;
    /// the defaults below are used for missing keys. Pass score and star thresholds come from the shared DrillTuning.
    /// </summary>
    [Serializable]
    public class ExtinguisherTuning
    {
        // Flow (seconds).
        public float smokeOnlySeconds = 5f;      // bin smoulders, then flames show
        public float flamesAfterSeenSeconds = 2f; // the smoke has been in the camera this long before the flames show
        public float smokeMaxSeconds = 15f;      // flames show anyway, found or not
        // The fire spreads to the next desk once it has burned strongly (smouldering included) for this long in total,
        // whether or not the learner sprayed a little: a short burst then waiting does not stop it.
        public float spreadSeconds = 40f;
        public float spreadStrength01 = 0.7f;    // "strongly" = fire strength at or above this share
        public float leaveAfterSpreadSeconds = 20f;
        public float timeoutSeconds = 120f;
        public float timeGraceSeconds = 60f;     // score loses timePenaltyPerSecond for each second past this
        public float escapeMaxScore = 80f;       // the fire was not put out

        // Situations: a large fire spreads sooner; leaving is then the full-score answer.
        public float largeFireSpreadSeconds = 30f;
        // Reignition: embers flare up again this long after the fire looked out, at this share of full strength.
        public float reigniteAfterSeconds = 4f;
        public float reigniteStrength01 = 0.4f;
        public float reigniteReactSeconds = 6f;  // spraying the base later than this counts as a slow reaction
        // Powder on the embers for this long in total cools them: no flare-up. Letting go of the trigger first is required.
        public float emberCoolSeconds = 1.5f;
        // LiDAR / ARCore depth: real desks and people hide the virtual fire behind them.
        public bool useOcclusion = true;

        // Holds (seconds) and reach (horizontal metres).
        public float pickupHoldSeconds = 1f;
        public float leaveHoldSeconds = 2f;
        public float extinguisherReach = 0.8f;
        public float doorReach = 0.8f;

        // Extinguisher: 4 kg ABC powder, about 9 s of continuous discharge. The gauge shows green in this drill.
        public float powderSeconds = 9f;
        public bool gaugeGreen = true;

        // Fire health 0..100 and how fast it changes (per second).
        public float fireHealth = 100f;
        public float damageSweepingBase = 20f;   // aimed at the base and sweeping
        public float damageStillBase = 8f;       // aimed at the base, not sweeping
        public float regrowPerSecond = 5f;       // not spraying while still burning
        public float damageFlames = 0f;          // aimed a little high, into the lower flames: some powder still lands (0 = none)

        // Fire shape (metres) used to tell where the aim ray goes.
        public float fireRadius = 0.3f;
        public float aimMargin = 0.25f;
        public float floorSkirt = 0.3f;          // aiming at the floor just in front of the bin still counts as the base
        public float baseHeight = 0.35f;
        public float flameTop = 1.2f;

        // Distance to the fire (horizontal metres).
        public float idealMinDistance = 1.5f;
        public float idealMaxDistance = 2.5f;
        public float sprayRange = 3.0f;          // farther than this the powder does not reach
        public float tooCloseDistance = 1.0f;
        public float tooCloseSeconds = 2f;       // longer than this is a mistake
        public float tooCloseFailSeconds = 7f;   // staying this long without stepping back: burned, the drill ends

        // Sweep: the aim must turn at least this fast, and not stop for longer than sweepIdleSeconds.
        public float sweepMinDegreesPerSecond = 20f;
        public float sweepIdleSeconds = 1f;

        // After the fire is out: keep the camera on it this long before reporting.
        public float watchSeconds = 5f;

        // Mistake when more than this share of the powder went anywhere but the base.
        public float maxWastedShare = 1f / 3f;

        // The door counts as "behind you" when the angle between the fire and the door, seen from the learner, is at least this.
        public float doorBehindMinAngle = 90f;

        public string emergencyNumber = "114";
    }
}
