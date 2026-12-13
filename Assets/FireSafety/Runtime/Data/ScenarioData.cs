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
    }

    [Serializable]
    public class ScenarioDefinition
    {
        public string id;
        public string title;
        public string description;
        public bool enabled;
        public ScenarioItem[] items = new ScenarioItem[0];

        public ScenarioItem FindKind(string kind)
        {
            if (items == null) return null;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null && items[i].kind == kind) return items[i];
            }
            return null;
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
    }
}
