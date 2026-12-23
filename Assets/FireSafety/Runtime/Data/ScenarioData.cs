using System;
using UnityEngine;

namespace FireSafety
{
    /// <summary>Every tunable number of the drill. Loaded from scenario_data.json; the defaults below are used for missing keys.</summary>
    [Serializable]
    public class DrillTuning
    {
        [Header("Smoke layer (factor of the learner's standing height H)")]
        public float smokeStartFactor = 0.95f;
        public float smokeEndFactor = 0.65f;
        public float smokeDescentSeconds = 25f;
        public float airDepletionSeconds = 12f;
        public float airRefillRatio = 1f / 6f;

        [Header("Fire")]
        public float fireRadiusStart = 1.0f;
        public float fireRadiusEnd = 1.5f;
        public float fireSpreadSeconds = 60f;
        public float fireCoreRadius = 0.5f;

        [Header("Flow")]
        public float countdownSeconds = 3f;
        public float assemblyHoldSeconds = 3f;
        public float timeoutSeconds = 180f;

        [Header("Score")]
        public float passScore = 70f;
        public float star3Score = 90f;
        public float star2Score = 80f;
        public float star1Score = 70f;
        public float scoreBase = 100f;
        public float hazardPenalty = 10f;
        public float wrongActionPenalty = 10f;
        public float timePenaltyPerSecond = 0.5f;
        public float timeGraceSeconds = 90f;

        [Header("Room calibration")]
        public float minRoomLength = 3f;
        public float maxRoomLength = 8f;
        public float minStandingHeight = 1f;
        public float maxStandingHeight = 2f;
        public float scaleReferenceLength = 5f;
        public float minRadiusScale = 0.7f;
        public float maxRadiusScale = 1.4f;

        [Header("Triggers and decisions")]
        public float rearmMargin = 0.15f;
        public float bagDwellSeconds = 1.5f;
        public float reachDistance = 1.6f;
        public float returnInsideV = 0.75f;
        public float pathSampleInterval = 0.25f;
    }

    /// <summary>One object of a scenario. Position is normalized: u = right (-0.5..0.5 of the room length), v = forward (0 = start S, 1 = Door B E).</summary>
    [Serializable]
    public class ScenarioItem
    {
        public string id;
        public string label;
        public string kind;
        public float u;
        public float v;
        public float extraForwardMeters;
        public float radius;

        [Header("Fixed-room scenarios (metres from the room corner, x along the corridor wall, z into the room)")]
        public float x;
        public float z;
        public float width;
        public float depth;
        public float bottom;
        public float height;
    }

    [Serializable]
    public class ScenarioDefinition
    {
        public string id;
        public string title;
        public string description;
        public bool enabled;
        /// <summary>Playable but not finished: listed below the main scenario, under its own heading.</summary>
        public bool inProgress;
        public ScenarioItem[] items = new ScenarioItem[0];

        /// <summary>Fixed-room scenarios only: room size in metres (width along the corridor wall, depth into the room).</summary>
        public float roomWidth;
        public float roomDepth;

        /// <summary>Rules of the "only exit blocked" scenario; unused by the others.</summary>
        public BlockedExitTuning blockedExit = new BlockedExitTuning();

        /// <summary>Rules of the "small fire in the classroom" scenario (extinguisher); unused by the others.</summary>
        public ExtinguisherTuning extinguisher = new ExtinguisherTuning();

        /// <summary>Debrief questions for this scenario. Empty = use the shared quiz of the database.</summary>
        public QuizQuestion[] quiz = new QuizQuestion[0];

        public ScenarioItem FindKind(string kind)
        {
            if (items == null) return null;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null && items[i].kind == kind) return items[i];
            }
            return null;
        }

        public int CountKind(string kind)
        {
            int n = 0;
            if (items == null) return 0;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null && items[i].kind == kind) n++;
            }
            return n;
        }
    }

    [Serializable]
    public class QuizQuestion
    {
        public string question;
        public string[] options = new string[0];
        public int correctIndex;
        public string explanation;
    }

    [Serializable]
    public class ScenarioDatabase
    {
        public DrillTuning tuning = new DrillTuning();
        public ScenarioDefinition[] scenarios = new ScenarioDefinition[0];
        public QuizQuestion[] quiz = new QuizQuestion[0];

        public static ScenarioDatabase FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) throw new ArgumentException("Scenario JSON is empty.");
            var db = JsonUtility.FromJson<ScenarioDatabase>(json);
            if (db == null) throw new ArgumentException("Scenario JSON could not be parsed.");
            if (db.tuning == null) db.tuning = new DrillTuning();
            if (db.scenarios == null) db.scenarios = new ScenarioDefinition[0];
            if (db.quiz == null) db.quiz = new QuizQuestion[0];
            for (int i = 0; i < db.scenarios.Length; i++)
            {
                var s = db.scenarios[i];
                if (s == null) continue;
                if (s.items == null) s.items = new ScenarioItem[0];
                if (s.quiz == null) s.quiz = new QuizQuestion[0];
                if (s.blockedExit == null) s.blockedExit = new BlockedExitTuning();
                if (s.extinguisher == null) s.extinguisher = new ExtinguisherTuning();
            }
            return db;
        }

        public ScenarioDefinition Find(string scenarioId)
        {
            for (int i = 0; i < scenarios.Length; i++)
            {
                if (scenarios[i] != null && scenarios[i].id == scenarioId) return scenarios[i];
            }
            return null;
        }
    }

    /// <summary>Item kinds used in scenario_data.json.</summary>
    public static class ItemKind
    {
        public const string Bag = "Bag";
        public const string Fire = "Fire";
        public const string SmokeSource = "SmokeSource";
        public const string Desk = "Desk";
        public const string DoorA = "DoorA";
        public const string DoorB = "DoorB";
        public const string Assembly = "Assembly";
        public const string Extinguisher = "Extinguisher";

        // "Only exit blocked" scenario (fixed room, positions in metres).
        public const string MainDoor = "MainDoor";
        public const string CorridorWindow = "CorridorWindow";
        public const string OutsideWindow = "OutsideWindow";
        public const string Lectern = "Lectern";
    }
}
