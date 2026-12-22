using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace FireSafety
{
    /// <summary>
    /// Short taps of the phone's vibration motor, light to heavy: UIImpactFeedbackGenerator on iPhone
    /// (Plugins/iOS/FireSafetyHaptics.mm), a one-shot vibration on Android. Does nothing in the Editor.
    /// </summary>
    public static class Haptics
    {
        public enum Strength { Light = 0, Medium = 1, Heavy = 2 }

        public enum Notice { Success = 0, Warning = 1, Error = 2 }

        static float last = -10f;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void FireSafety_Haptic(int style);
        [DllImport("__Internal")]
        static extern void FireSafety_HapticNotice(int type);
#endif

        /// <summary>Plays one tap unless another played less than <paramref name="minInterval"/> seconds ago.</summary>
        public static void Play(Strength strength, float minInterval = 0.08f)
        {
            float now = Time.unscaledTime;
            if (now - last < minInterval) return;
            last = now;
#if UNITY_IOS && !UNITY_EDITOR
            FireSafety_Haptic((int)strength);
#elif UNITY_ANDROID && !UNITY_EDITOR
            AndroidVibrate(strength == Strength.Light ? 15L : strength == Strength.Medium ? 30L : 70L,
                strength == Strength.Light ? 90 : strength == Strength.Medium ? 170 : 255);
#endif
        }

        /// <summary>The phone's own "done", "careful" and "wrong" patterns; on Android one tap of matching strength.</summary>
        public static void Notify(Notice notice)
        {
            last = Time.unscaledTime;
#if UNITY_IOS && !UNITY_EDITOR
            FireSafety_HapticNotice((int)notice);
#elif UNITY_ANDROID && !UNITY_EDITOR
            AndroidVibrate(notice == Notice.Success ? 45L : notice == Notice.Warning ? 80L : 160L, notice == Notice.Success ? 170 : 255);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static int sdk = -1;
        static bool broken;

        static void AndroidVibrate(long ms, int amplitude)
        {
            if (broken) return;
            try
            {
                if (vibrator == null)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    }
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        sdk = version.GetStatic<int>("SDK_INT");
                    }
                }
                if (vibrator == null) return;
                if (sdk >= 26)
                {
                    using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude))
                    {
                        vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    vibrator.Call("vibrate", ms);
                }
            }
            catch (System.Exception e)
            {
                broken = true;
                Debug.LogWarning("[FireSafety] Haptics unavailable: " + e.Message);
            }
        }
#endif
    }

    /// <summary>
    /// Unity plays iPhone sound as "ambient", which the ring/silent switch mutes. A drill without its alarm teaches little,
    /// so the app plays like a video player instead: heard in silent mode, volume buttons as usual, other music keeps playing.
    /// </summary>
    public static class PhoneAudio
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void FireSafety_PlayInSilentMode();
#endif

        public static void PlayInSilentMode()
        {
#if UNITY_IOS && !UNITY_EDITOR
            FireSafety_PlayInSilentMode();
#endif
        }
    }
}
