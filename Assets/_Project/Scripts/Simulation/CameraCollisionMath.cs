using System;

namespace Novara.Simulation
{
    public static class CameraCollisionMath
    {
        public static float ClampPitch(float pitchDeg, float minPitchDeg = -14f, float maxPitchDeg = 58f)
        {
            return Math.Clamp(pitchDeg, minPitchDeg, maxPitchDeg);
        }

        public static float ComputeSafeDistance(float desiredDistance, bool hitObstacle,
            float hitDistance, float wallBuffer = 0.45f, float minDistance = 1.6f)
        {
            if (!hitObstacle) return desiredDistance;
            float clamped = hitDistance - wallBuffer;
            return Math.Clamp(clamped, minDistance, desiredDistance);
        }

        public static float SmoothDistance(float currentDist, float targetDist, float dt,
            float snapInRate = 24f, float relaxOutRate = 6f)
        {
            float rate = targetDist < currentDist ? snapInRate : relaxOutRate;
            float alpha = 1f - MathF.Exp(-rate * MathF.Max(0f, dt));
            return currentDist + (targetDist - currentDist) * alpha;
        }
    }
}
