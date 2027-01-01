using UnityEngine;
using Novara.Simulation;

namespace Novara.Core
{
    [CreateAssetMenu(fileName = "NovaraConfig", menuName = "Novara/Vertical Slice Config")]
    public sealed class NovaraConfigAsset : ScriptableObject
    {
        [Header("Startup")]
        public QualityTier defaultAndroidQuality = QualityTier.Balanced;
        public QualityTier defaultEditorQuality = QualityTier.Balanced;
        public TimeOfDayPreset initialTimeOfDay = TimeOfDayPreset.Day;
        public bool autoCycleTimeOfDay = false;
        [Range(0.01f, 2f)] public float hoursPerRealMinute = 0.25f;

        [Header("Player")]
        public float walkSpeed = 2.8f;
        public float runSpeed = 6.2f;
        public float sprintSpeed = 9.0f;
        public float jumpHeight = 1.55f;
        public float gravity = -19.62f;

        [Header("Hero Vehicle")]
        public float vehicleMassKg = 1480f;
        public float maxMotorTorqueNm = 900f;
        public float maxBrakeTorqueNm = 2400f;
        public float maxSpeedKmh = 165f;
        public float antiRollStiffness = 5200f;

        [Header("Economy & Prototype HUD")]
        public int startingCash = 25000;
        [Range(0, 5)] public int demoWantedStars = 0;

        [Header("Mobile Audio")]
        public bool muteAudioOnStart = false;
        [Range(0f, 1f)] public float masterVolume = 0.85f;
    }
}
