using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// Procedural audio: two-tone fire alarm, fire crackle that grows near the fire, cough when breathing smoke,
    /// plus short action sounds: a click (pin pulled, item taken), a rising chime (a step done), the hiss of the
    /// extinguisher while spraying. The alarm can fade out when the danger is over.
    /// </summary>
    public sealed class AlarmSynth : MonoBehaviour
    {
        const int Rate = 22050;
        AudioSource alarm;
        AudioSource crackle;
        AudioSource cough;
        AudioClip coughClip;
        float coughTimer;
        AudioSource effects;
        AudioClip clickClip;
        AudioClip chimeClip;
        AudioSource hiss;
        AudioClip doorClip;
        AudioClip successClip;
        AudioClip failClip;
        AudioClip lockedClip;
        AudioClip tickClip;
        float hissTarget;
        float crackleTarget;
        bool playing;
        float alarmTarget = 0.35f;

        void Awake()
        {
            alarm = MakeSource("Alarm", MakeAlarm(), true, 0.35f);
            crackle = MakeSource("Crackle", Clip("Crackle", DrillSounds.Fire(Rate)), true, 0f);
            coughClip = MakeCough();
            cough = MakeSource("Cough", coughClip, false, 0.8f);
            clickClip = MakeClick();
            chimeClip = MakeChime();
            doorClip = Clip("Door", DrillSounds.Door(Rate));
            successClip = Clip("Success", DrillSounds.Notes(Rate, 0.13f, 659f, 784f, 1047f, 1319f));
            failClip = Clip("Fail", DrillSounds.Notes(Rate, 0.24f, 523f, 392f));
            lockedClip = Clip("Locked", DrillSounds.Locked(Rate));
            tickClip = Clip("Tick", DrillSounds.Tick(Rate));
            PhoneAudio.PlayInSilentMode();
            effects = MakeSource("Effects", null, false, 0.9f);
            hiss = MakeSource("Hiss", MakeHiss(), true, 0f);
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus) PhoneAudio.PlayInSilentMode();
        }

        /// <summary>Volumes glide: a jump from silence to full (or back) is heard as a click.</summary>
        void Update()
        {
            if (!playing) return;
            float dt = Time.unscaledDeltaTime;
            hiss.volume = Mathf.MoveTowards(hiss.volume, hissTarget, dt * (hissTarget > hiss.volume ? 7f : 4f));
            crackle.volume = Mathf.MoveTowards(crackle.volume, crackleTarget, dt * 1.5f);
        }

        AudioSource MakeSource(string n, AudioClip clip, bool loop, float volume)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = loop;
            s.volume = volume;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        /// <param name="withAlarm">False when the learner has to raise the alarm first (the bell starts with StartAlarm).</param>
        public void StartDrill(bool withAlarm = true)
        {
            alarmTarget = 0.35f;
            alarm.volume = alarmTarget;
            if (withAlarm) alarm.Play();
            else alarm.Stop();
            crackle.volume = crackleTarget = 0f;
            crackle.Play();
            hiss.volume = hissTarget = 0f;
            hiss.Play();
            playing = true;
            PhoneAudio.PlayInSilentMode();
            coughTimer = 0f;
        }

        public void StopAll()
        {
            playing = false;
            if (alarm != null) alarm.Stop();
            if (crackle != null) crackle.Stop();
            if (hiss != null) hiss.Stop();
        }

        /// <summary>Starts the fire bell (after the learner raised the alarm).</summary>
        public void StartAlarm()
        {
            alarmTarget = 0.35f;
            alarm.volume = alarmTarget;
            if (!alarm.isPlaying) alarm.Play();
        }

        /// <summary>Fades the fire bell out over about a second (fire out, learner outside).</summary>
        public void FadeAlarm()
        {
            alarmTarget = 0f;
        }

        /// <summary>Short click: pin pulled, extinguisher taken, window shut.</summary>
        public void Click()
        {
            if (effects != null) effects.PlayOneShot(clickClip, 0.9f);
        }

        /// <summary>Rising two-note chime: a step of the drill done.</summary>
        public void Chime()
        {
            if (effects != null) effects.PlayOneShot(chimeClip, 0.7f);
        }

        /// <summary>The classroom door shuts behind the learner.</summary>
        public void Door()
        {
            if (effects != null) effects.PlayOneShot(doorClip, 1f);
        }

        /// <summary>Which side the fire is on: -1 left, 1 right (heard with headphones or in landscape stereo).</summary>
        public void SetFirePan(float pan)
        {
            if (crackle != null) crackle.panStereo = Mathf.Clamp(pan, -1f, 1f) * 0.8f;
        }

        /// <summary>Extinguisher hiss on while spraying; it dies down with the last of the powder.</summary>
        public void SetSpray(bool on, float powder01 = 1f)
        {
            hissTarget = on ? 0.55f * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(powder01 / 0.15f)) : 0f;
        }

        /// <summary>The drill is over: a rising tune when passed, two falling notes when not.</summary>
        public void Result(bool passed)
        {
            if (effects != null) effects.PlayOneShot(passed ? successClip : failClip, 0.8f);
        }

        /// <summary>The lever does not move: the pin is still in.</summary>
        public void Locked()
        {
            if (effects != null) effects.PlayOneShot(lockedClip, 0.9f);
        }

        /// <summary>Soft tick of a HUD button or keypad digit.</summary>
        public void TapTick()
        {
            if (effects != null) effects.PlayOneShot(tickClip, 0.5f);
        }

        /// <summary>Call every drill frame.</summary>
        /// <param name="level">Size of the fire: 1 normal, less when it dies down, more for a large one.</param>
        /// <param name="far">Share of the volume still heard from across the room.</param>
        public void Tick(float distanceToFire, bool breathingSmoke, float dt, float level = 1f, float far = 0f)
        {
            // The bell steps back while spraying, so the hiss and the fire are heard.
            float bell = hissTarget > 0f ? alarmTarget * 0.5f : alarmTarget;
            if (alarm.isPlaying && !Mathf.Approximately(alarm.volume, bell))
            {
                alarm.volume = Mathf.MoveTowards(alarm.volume, bell, dt * 0.35f);
                if (alarm.volume <= 0.001f && alarmTarget <= 0f) alarm.Stop();
            }
            float near = Mathf.Clamp01(1f - (distanceToFire - 0.5f) / 3.5f);
            crackleTarget = distanceToFire > 50f ? 0f : Mathf.Clamp01(Mathf.Lerp(far, 1f, near) * 0.6f * level);
            if (breathingSmoke)
            {
                coughTimer -= dt;
                if (coughTimer <= 0f)
                {
                    cough.PlayOneShot(coughClip);
                    coughTimer = 2.5f + UnityEngine.Random.value;
                }
            }
            else
            {
                coughTimer = Mathf.Min(coughTimer, 0.5f);
            }
        }

        /// <summary>School fire bell: a hammer hitting a metal gong 14 times a second, with its uneven overtones.</summary>
        static AudioClip MakeAlarm()
        {
            int n = Rate * 2;
            var data = new float[n];
            float[] freq = { 1150f, 1705f, 2480f, 3390f, 4310f };
            float[] amp = { 0.34f, 0.26f, 0.2f, 0.12f, 0.08f };
            int gap = n / 28;
            for (int hit = 0; hit < 28; hit++)
            {
                float loud = hit % 2 == 0 ? 1f : 0.82f;
                // Each stroke rings over the next ones; writing past the end wraps, so the loop has no seam.
                for (int i = 0; i < gap * 4; i++)
                {
                    float t = i / (float)Rate;
                    float v = 0f;
                    for (int p = 0; p < freq.Length; p++) v += amp[p] * Mathf.Sin(2f * Mathf.PI * freq[p] * t) * Mathf.Exp(-t * (7f + 5f * p));
                    data[(hit * gap + i) % n] += v * loud * Mathf.Clamp01(i / 12f);
                }
            }
            float peak = 0.001f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            for (int i = 0; i < n; i++) data[i] *= 0.7f / peak;
            var clip = AudioClip.Create("Alarm", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeClick()
        {
            int n = Mathf.RoundToInt(Rate * 0.06f);
            var data = new float[n];
            var rng = new System.Random(3);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float env = Mathf.Exp(-t * 18f);
                float tone = Mathf.Sin(2f * Mathf.PI * 2400f * i / Rate) * 0.6f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.5f;
                data[i] = (tone + noise) * env * 0.8f;
            }
            var clip = AudioClip.Create("Click", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeChime()
        {
            int note = Mathf.RoundToInt(Rate * 0.14f);
            var data = new float[note * 2 + Rate / 10];
            float[] freqs = { 784f, 1175f };
            for (int k = 0; k < 2; k++)
            {
                for (int i = 0; i < note + Rate / 10; i++)
                {
                    int j = k * note + i;
                    if (j >= data.Length) break;
                    float env = Mathf.Clamp01(i / 150f) * Mathf.Exp(-i / (float)Rate * 9f);
                    data[j] += Mathf.Sin(2f * Mathf.PI * freqs[k] * i / Rate) * 0.45f * env;
                }
            }
            var clip = AudioClip.Create("Chime", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeHiss()
        {
            var rng = new System.Random(5);
            int n = Rate;
            var data = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // High-passed noise: the hiss of powder under pressure.
                data[i] = (white - prev) * 0.35f;
                prev = white;
            }
            var clip = AudioClip.Create("Hiss", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeCough()
        {
            var rng = new System.Random(11);
            int n = Mathf.RoundToInt(Rate * 0.45f);
            var data = new float[n];
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float burst = t < 0.5f ? Mathf.Sin(t / 0.5f * Mathf.PI) : 0.5f * Mathf.Sin((t - 0.5f) / 0.5f * Mathf.PI);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                low = Mathf.Lerp(low, white, 0.25f);
                data[i] = low * burst * 0.8f;
            }
            var clip = AudioClip.Create("Cough", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    /// <summary>Vibration on hazards, at most once per second.</summary>
    public static class Buzz
    {
        static float last = -10f;

        public static void Pulse()
        {
            float now = Time.unscaledTime;
            if (now - last < 1f) return;
            last = now;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }

    /// <summary>Smoothed FPS for the HUD, average and minimum after a 2 s warm-up, and an automatic performance mode.</summary>
    public sealed class FrameStats
    {
        float smoothed = 60f;
        float elapsed;
        float sum;
        int frames;
        float lowTimer;
        int shownFps = -1;

        public float Min { get; private set; } = float.MaxValue;
        public float Average => frames > 0 ? sum / frames : 0f;
        public int PerfLevel { get; private set; }
        public float EmissionScale => PerfLevel == 0 ? 1f : (PerfLevel == 1 ? 0.5f : 0.25f);
        public string Label { get; private set; } = "FPS --";

        public void Reset()
        {
            elapsed = 0f;
            sum = 0f;
            frames = 0;
            lowTimer = 0f;
            Min = float.MaxValue;
            PerfLevel = 0;
        }

        /// <returns>true when the performance level just changed.</returns>
        public bool Tick(float unscaledDt)
        {
            if (unscaledDt <= 0f) return false;
            float fps = 1f / unscaledDt;
            smoothed = Mathf.Lerp(smoothed, fps, 0.1f);
            elapsed += unscaledDt;

            int rounded = Mathf.RoundToInt(smoothed);
            if (rounded != shownFps)
            {
                shownFps = rounded;
                Label = "FPS " + rounded;
            }

            if (elapsed > 2f)
            {
                sum += fps;
                frames++;
                if (fps < Min) Min = fps;
            }

            if (smoothed < 50f && PerfLevel < 2)
            {
                lowTimer += unscaledDt;
                if (lowTimer >= 3f)
                {
                    lowTimer = 0f;
                    PerfLevel++;
                    return true;
                }
            }
            else
            {
                lowTimer = 0f;
            }
            return false;
        }

        public float MinOrZero => Min == float.MaxValue ? 0f : Min;
    }

    /// <summary>One CSV row per drill (UTF-8, invariant culture) in Application.persistentDataPath/drill_log.csv.</summary>
    public static class DrillLog
    {
        const string Header = "timestamp,scenario,result,reason,seconds,score,stars,hazard_contacts,wrong_actions,min_air,breathed_smoke_s,picked_bag,used_extinguisher,went_door_a,returned_inside,fps_avg,fps_min,quiz_correct,quiz_total,mode,situation,leave_cause,powder_used_s,base_pct,sweep_pct,gauge_misreads,reignite_reaction_s";

        public static string FilePath => Path.Combine(Application.persistentDataPath, "drill_log.csv");

        /// <summary>A log written with fewer columns is renamed, so one file never mixes two layouts.</summary>
        static void KeepOldLog()
        {
            if (!File.Exists(FilePath)) return;
            string first;
            using (var reader = new StreamReader(FilePath)) first = reader.ReadLine();
            if (first == Header) return;
            File.Move(FilePath, FilePath.Replace(".csv", "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".csv"));
        }

        public static void Append(DrillResult r, string scenarioId, int quizCorrect, int quizTotal)
        {
            try
            {
                var ci = CultureInfo.InvariantCulture;
                var sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", ci)).Append(',');
                sb.Append(scenarioId).Append(',');
                sb.Append(r.Passed ? "pass" : "fail").Append(',');
                sb.Append('"').Append((r.Reason ?? string.Empty).Replace("\"", "'")).Append('"').Append(',');
                sb.Append(r.Seconds.ToString("0.0", ci)).Append(',');
                sb.Append(r.Score.ToString("0", ci)).Append(',');
                sb.Append(r.Stars).Append(',');
                sb.Append(r.HazardContacts).Append(',');
                sb.Append(r.WrongActions).Append(',');
                sb.Append(r.MinAir.ToString("0.00", ci)).Append(',');
                sb.Append(r.BreathedSmokeSeconds.ToString("0.0", ci)).Append(',');
                sb.Append(r.PickedBag ? 1 : 0).Append(',');
                sb.Append(r.UsedExtinguisher ? 1 : 0).Append(',');
                sb.Append(r.WentDoorA ? 1 : 0).Append(',');
                sb.Append(r.ReturnedInside ? 1 : 0).Append(',');
                sb.Append(r.FpsAverage.ToString("0.0", ci)).Append(',');
                sb.Append(r.FpsMin.ToString("0.0", ci)).Append(',');
                sb.Append(quizCorrect).Append(',');
                sb.Append(quizTotal).Append(',');
                sb.Append(r.Mode).Append(',');
                sb.Append(r.Situation).Append(',');
                sb.Append(r.LeaveCause).Append(',');
                sb.Append(r.PowderUsed.ToString("0.0", ci)).Append(',');
                sb.Append((r.BaseShare * 100f).ToString("0", ci)).Append(',');
                sb.Append((r.SweepShare * 100f).ToString("0", ci)).Append(',');
                sb.Append(r.GaugeMisreads).Append(',');
                if (r.ReactionSeconds >= 0f) sb.Append(r.ReactionSeconds.ToString("0.0", ci));

                KeepOldLog();

                bool isNew = !File.Exists(FilePath);
                using (var w = new StreamWriter(FilePath, true, new UTF8Encoding(false)))
                {
                    if (isNew) w.WriteLine(Header);
                    w.WriteLine(sb.ToString());
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FireSafety] Could not write drill log: " + e.Message);
            }
        }
    }
}
