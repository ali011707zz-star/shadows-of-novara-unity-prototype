using System;
using UnityEngine;
using Novara.Simulation;

namespace Novara.Core
{
    public static class GameState
    {
        public static event Action<bool> OnVehicleModeChanged;
        public static event Action<QualityTier> OnQualityTierChanged;
        public static event Action<TimeOfDayPreset> OnTimePresetChanged;
        public static event Action<int> OnCashChanged;

        public static bool IsDriving { get; private set; }
        public static QualityTier CurrentQuality { get; private set; } = QualityTier.Performance;
        public static TimeOfDayPreset CurrentTimePreset { get; private set; } = TimeOfDayPreset.Day;
        public static int Cash { get; private set; } = 25000;
        public static int WantedStars { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnVehicleModeChanged = null;
            OnQualityTierChanged = null;
            OnTimePresetChanged = null;
            OnCashChanged = null;
            IsDriving = false;
            CurrentQuality = QualityTier.Performance;
            CurrentTimePreset = TimeOfDayPreset.Day;
            Cash = 25000;
            WantedStars = 0;
        }

        public static void SetDriving(bool driving)
        {
            if (IsDriving == driving) return;
            IsDriving = driving;
            OnVehicleModeChanged?.Invoke(driving);
        }

        public static void SetQuality(QualityTier tier)
        {
            CurrentQuality = tier;
            OnQualityTierChanged?.Invoke(tier);
        }

        public static void SetTimePreset(TimeOfDayPreset preset)
        {
            CurrentTimePreset = preset;
            OnTimePresetChanged?.Invoke(preset);
        }

        public static void SetCash(int value)
        {
            Cash = Mathf.Max(0, value);
            OnCashChanged?.Invoke(Cash);
        }

        public static void SetWantedStars(int stars)
        {
            WantedStars = Mathf.Clamp(stars, 0, 5);
        }
    }
}
