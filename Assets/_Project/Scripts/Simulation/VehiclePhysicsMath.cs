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
        private static readonly float[] GearRatios = { 3.20f, 2.15f, 1.50f, 1.12f, 0.88f };
        private const float FinalDrive = 3.42f;
        private const float IdleRpm = 900f;
        private const float RedlineRpm = 6400f;

        public static float ComputeSpeedSensitiveSteerDeg(float steerInput, float speedMs,
            float maxLowSpeedDeg = 32f, float maxHighSpeedDeg = 13f)
        {
            float t = Math.Clamp(MathF.Abs(speedMs) / 28f, 0f, 1f);
            float maxAngle = maxLowSpeedDeg + (maxHighSpeedDeg - maxLowSpeedDeg) * t;
            return Math.Clamp(steerInput, -1f, 1f) * maxAngle;
        }

        public static int SelectAutomaticGear(float speedKmh, int currentGear)
        {
            float abs = MathF.Abs(speedKmh);
            int g = Math.Clamp(currentGear, 1, GearRatios.Length);
            float[] upshift = { 0f, 24f, 44f, 66f, 88f, 999f };
            float[] downshift = { 0f, 0f, 18f, 36f, 56f, 76f };

            if (g < GearRatios.Length && abs > upshift[g]) return g + 1;
            if (g > 1 && abs < downshift[g]) return g - 1;
            return g;
        }

        public static float EvaluateTorqueCurve(float rpm, float maxTorqueNm = 420f)
        {
            float n = Math.Clamp((rpm - IdleRpm) / (RedlineRpm - IdleRpm), 0f, 1f);
            // Smooth mid-range peak around 0.55 RPM
            float factor = 0.62f + 0.38f * MathF.Sin(n * MathF.PI);
            return maxTorqueNm * factor;
        }

        public static float ComputeDriveInput(float speedMs, float throttle, float brake)
        {
            float safeBrake = Math.Clamp(brake, 0f, 1f);
            if (safeBrake > 0.05f)
                return MathF.Abs(speedMs) < 1.2f ? -safeBrake * 0.65f : 0f;
            return Math.Clamp(throttle, -1f, 1f);
        }

        public static VehicleDrivetrainState ComputeDrivetrain(float speedMs, float throttle,
            float steerInput, int currentGear, float maxSpeedKmh = 165f)
        {
            float speedKmh = speedMs * 3.6f;
            int gear = SelectAutomaticGear(speedKmh, currentGear);
            float gearRatio = GearRatios[gear - 1];
            float wheelRpm = MathF.Abs(speedMs) / (2f * MathF.PI * 0.34f) * 60f;
            float rpm = Math.Clamp(wheelRpm * gearRatio * FinalDrive + IdleRpm, IdleRpm, RedlineRpm);
            if (MathF.Abs(speedMs) < 1.0f && MathF.Abs(throttle) > 0.1f)
                rpm = MathF.Min(RedlineRpm, IdleRpm + MathF.Abs(throttle) * 2600f);

            float speedLimitFade = Math.Clamp(
                1f - (MathF.Abs(speedKmh) / MathF.Max(1f, maxSpeedKmh)) * 0.95f, 0.05f, 1f);
            float wheelTorque = EvaluateTorqueCurve(rpm) * gearRatio * FinalDrive * 0.82f
                * Math.Clamp(throttle, -1f, 1f) * speedLimitFade * 0.5f;
            float steerDeg = ComputeSpeedSensitiveSteerDeg(steerInput, speedMs);
            float pitch = 0.72f + (rpm - IdleRpm) / (RedlineRpm - IdleRpm) * 1.15f;

            return new VehicleDrivetrainState(speedKmh, gear, rpm, pitch, wheelTorque, steerDeg);
        }

        public static float ComputeAntiRollForce(float leftCompression, float rightCompression, float antiRollStiffness)
        {
            return (leftCompression - rightCompression) * antiRollStiffness;
        }
    }
}
