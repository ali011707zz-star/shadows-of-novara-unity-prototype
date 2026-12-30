using System;

namespace Novara.Simulation
{
    public readonly struct VehicleDrivetrainState
    {
        public readonly float SpeedKmh;
        public readonly int Gear;
        public readonly float EngineRpm;
        public readonly float EnginePitch;
        public readonly float WheelTorqueNm;
        public readonly float SteerAngleDeg;

        public VehicleDrivetrainState(float speedKmh, int gear, float engineRpm,
            float enginePitch, float wheelTorqueNm, float steerAngleDeg)
        {
            SpeedKmh = speedKmh;
            Gear = gear;
            EngineRpm = engineRpm;
            EnginePitch = enginePitch;
            WheelTorqueNm = wheelTorqueNm;
            SteerAngleDeg = steerAngleDeg;
        }
    }

    public static class VehiclePhysicsMath
    {
        private static readonly float[] GearRatios = { 3.35f, 2.22f, 1.54f, 1.15f, 0.88f };
        private const float FinalDrive = 3.55f;
        private const float IdleRpm = 900f;
        private const float RedlineRpm = 6800f;

        public static float ComputeSpeedSensitiveSteerDeg(float steerInput, float speedMs,
            float maxLowSpeedDeg = 34f, float maxHighSpeedDeg = 11.5f)
        {
            float t = Math.Clamp(MathF.Abs(speedMs) / 36f, 0f, 1f);
            float maxAngle = maxLowSpeedDeg + (maxHighSpeedDeg - maxLowSpeedDeg) * t;
            return Math.Clamp(steerInput, -1f, 1f) * maxAngle;
        }

        public static int SelectAutomaticGear(float speedKmh, int currentGear)
        {
            float abs = MathF.Abs(speedKmh);
            int g = Math.Clamp(currentGear, 1, GearRatios.Length);
            float[] upshift = { 0f, 32f, 60f, 92f, 128f, 999f };
            float[] downshift = { 0f, 0f, 22f, 46f, 74f, 108f };
            if (g < GearRatios.Length && abs > upshift[g]) return g + 1;
            if (g > 1 && abs < downshift[g]) return g - 1;
            return g;
        }

        public static float EvaluateTorqueCurve(float rpm, float maxEngineTorqueNm = 460f)
        {
            float n = Math.Clamp((rpm - IdleRpm) / (RedlineRpm - IdleRpm), 0f, 1f);
            // Responsive low-end launch torque peaking smoothly in mid-range
            float factor = 0.72f + 0.28f * MathF.Sin(n * MathF.PI);
            return maxEngineTorqueNm * factor;
        }

        public static VehicleDrivetrainState ComputeDrivetrain(float speedMs, float throttle,
            float steerInput, int currentGear, float maxSpeedKmh = 165f)
        {
            float speedKmh = speedMs * 3.6f;
            int gear = SelectAutomaticGear(speedKmh, currentGear);
            float gearRatio = GearRatios[gear - 1];
            float wheelRpm = MathF.Abs(speedMs) / (2f * MathF.PI * 0.35f) * 60f;
            float rpm = Math.Clamp(wheelRpm * gearRatio * FinalDrive + IdleRpm, IdleRpm, RedlineRpm);
            if (MathF.Abs(speedMs) < 1.5f && MathF.Abs(throttle) > 0.1f)
                rpm = Math.Min(RedlineRpm, IdleRpm + MathF.Abs(throttle) * 2900f);

            // Real wheel torque scales with gear ratio & final drive (fixes sluggish 36 km/h launch!)
            float speedRatio = Math.Clamp(MathF.Abs(speedKmh) / MathF.Max(40f, maxSpeedKmh), 0f, 1.15f);
            float speedLimitFade = speedRatio >= 1f ? 0f : Math.Clamp(1f - speedRatio * 0.78f, 0.18f, 1f);
            float gearMultiplier = Math.Clamp(gearRatio * FinalDrive * 0.34f, 0.95f, 3.85f);
            float torque = EvaluateTorqueCurve(rpm) * gearMultiplier * Math.Clamp(throttle, -1f, 1f) * speedLimitFade;

            float steerDeg = ComputeSpeedSensitiveSteerDeg(steerInput, speedMs);
            float pitch = 0.74f + (rpm - IdleRpm) / (RedlineRpm - IdleRpm) * 1.18f;
            return new VehicleDrivetrainState(speedKmh, gear, rpm, pitch, torque, steerDeg);
        }

        public static float ComputeAntiRollForce(float leftCompression, float rightCompression, float antiRollStiffness)
        {
            return (leftCompression - rightCompression) * antiRollStiffness;
        }
    }
}
