using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// The calibrated room: S = start point, E = Door B point (both on the floor), H = standing height.
    /// f = horizontal direction S->E, r = up x f, L = horizontal |E - S|.
    /// world(u, v) = S + r*(u*L) + f*(v*L), on the floor height of S.
    /// </summary>
    public readonly struct RoomFrame
    {
        public readonly Vector3 Start;
        public readonly Vector3 End;
        public readonly Vector3 Forward;
        public readonly Vector3 Right;
        public readonly float Length;
        public readonly float StandingHeight;
        public readonly float RadiusScale;

        RoomFrame(Vector3 start, Vector3 end, Vector3 forward, Vector3 right, float length, float standingHeight, float radiusScale)
        {
            Start = start;
            End = end;
            Forward = forward;
            Right = right;
            Length = length;
            StandingHeight = standingHeight;
            RadiusScale = radiusScale;
        }

        public static RoomFrame Create(Vector3 start, Vector3 end, float standingHeight, DrillTuning t)
        {
            Vector3 flat = end - start;
            flat.y = 0f;
            float length = flat.magnitude;
            Vector3 forward = length > 0.0001f ? flat / length : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float h = Mathf.Clamp(standingHeight, t.minStandingHeight, t.maxStandingHeight);
            float k = DrillRules.RadiusScale(length, t.scaleReferenceLength, t.minRadiusScale, t.maxRadiusScale);
            return new RoomFrame(start, end, forward, right, length, h, k);
        }

        public Vector3 ToWorld(float u, float v, float extraForwardMeters = 0f)
        {
            Vector3 p = Start + Right * (u * Length) + Forward * (v * Length + extraForwardMeters);
            p.y = Start.y;
            return p;
        }

        public Vector3 ToWorld(ScenarioItem item)
        {
            return ToWorld(item.u, item.v, item.extraForwardMeters);
        }

        /// <summary>Inverse of ToWorld on the floor plane: x = u, y = v.</summary>
        public Vector2 ToNormalized(Vector3 world)
        {
            if (Length < 0.0001f) return Vector2.zero;
            Vector3 d = world - Start;
            d.y = 0f;
            return new Vector2(Vector3.Dot(d, Right) / Length, Vector3.Dot(d, Forward) / Length);
        }

        public float Scale(float radiusMeters)
        {
            return radiusMeters * RadiusScale;
        }

        /// <summary>Rotation whose +Z points from S towards Door B.</summary>
        public Quaternion FacingDoorB => Quaternion.LookRotation(Forward, Vector3.up);
    }
}
