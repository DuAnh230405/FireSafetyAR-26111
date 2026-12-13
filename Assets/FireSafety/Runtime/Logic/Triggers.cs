using UnityEngine;

namespace FireSafety
{
    /// <summary>Breathable air: drains while the phone is above the smoke layer, refills slowly when crouching.</summary>
    public sealed class AirTank
    {
        readonly float depletionSeconds;
        readonly float refillRatio;

        public float Air { get; private set; } = 1f;
        public float MinAir { get; private set; } = 1f;
        public bool IsEmpty => Air <= 0f;

        public AirTank(float depletionSeconds, float refillRatio)
        {
            this.depletionSeconds = Mathf.Max(0.01f, depletionSeconds);
            this.refillRatio = Mathf.Max(0f, refillRatio);
        }

        public void Tick(bool inSmoke, float deltaSeconds)
        {
            float rate = 1f / depletionSeconds;
            Air += inSmoke ? -rate * deltaSeconds : rate * refillRatio * deltaSeconds;
            Air = Mathf.Clamp01(Air);
            if (Air < MinAir) MinAir = Air;
        }
    }

    /// <summary>Counts each entry into a circle once; re-arms after the learner leaves by a margin.</summary>
    public sealed class EntryTrigger
    {
        readonly float rearmMargin;
        bool armed = true;

        public int Count { get; private set; }
        public bool Inside { get; private set; }

        public EntryTrigger(float rearmMargin)
        {
            this.rearmMargin = rearmMargin;
        }

        /// <returns>true on the frame of a new entry.</returns>
        public bool Update(float distance, float radius)
        {
            Inside = distance < radius;
            if (armed && Inside)
            {
                armed = false;
                Count++;
                return true;
            }
            if (!armed && distance > radius + rearmMargin) armed = true;
            return false;
        }
    }

    /// <summary>Fires once when the learner stays inside a circle for a dwell time; walking past does not count.</summary>
    public sealed class DwellTrigger
    {
        readonly float dwellSeconds;
        readonly float rearmMargin;
        float timer;
        bool armed = true;

        public int Count { get; private set; }

        public DwellTrigger(float dwellSeconds, float rearmMargin)
        {
            this.dwellSeconds = dwellSeconds;
            this.rearmMargin = rearmMargin;
        }

        public bool Update(float distance, float radius, float deltaSeconds)
        {
            if (distance < radius)
            {
                timer += deltaSeconds;
                if (armed && timer >= dwellSeconds)
                {
                    armed = false;
                    Count++;
                    return true;
                }
                return false;
            }

            timer = 0f;
            if (!armed && distance > radius + rearmMargin) armed = true;
            return false;
        }
    }
}
