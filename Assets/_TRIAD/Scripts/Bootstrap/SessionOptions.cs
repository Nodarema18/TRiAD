using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Choices that survive a scene reload, and settings that survive a restart.</summary>
    public static class SessionOptions
    {
        private const string SensitivityKey = "triad.sensitivity";
        private const string VolumeKey = "triad.volume";

        public static Faction PreferredFaction = Faction.None;
        public static bool StartImmediately;

        public static float MouseSensitivity
        {
            get { return PlayerPrefs.GetFloat(SensitivityKey, 2f); }
            set { PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, 0.25f, 8f)); }
        }

        public static float Volume
        {
            get { return PlayerPrefs.GetFloat(VolumeKey, 0.8f); }
            set
            {
                float clamped = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(VolumeKey, clamped);
                AudioListener.volume = clamped;
            }
        }
    }
}
