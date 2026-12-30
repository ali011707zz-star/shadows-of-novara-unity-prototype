using System;
using System.Collections.Generic;

namespace Novara.Simulation
{
    public sealed class TrafficSignalController
    {
        public float GreenDuration { get; }
        public float YellowDuration { get; }
        public float AllRedDuration { get; }

        public float Timer { get; private set; }
        public int PhaseIndex { get; private set; } // 0:NS Green, 1:NS Yellow, 2:AllRed, 3:EW Green, 4:EW Yellow, 5:AllRed

        public TrafficSignalController(float greenDuration = 10f, float yellowDuration = 2.5f, float allRedDuration = 1.0f)
        {
            GreenDuration = MathF.Max(2f, greenDuration);
            YellowDuration = MathF.Max(0.5f, yellowDuration);
            AllRedDuration = MathF.Max(0.25f, allRedDuration);
        }

        public void Step(float dt)
        {
            if (dt <= 0f) return;
            Timer += dt;
            float dur = CurrentPhaseDuration();
            while (Timer >= dur)
            {
                Timer -= dur;
                PhaseIndex = (PhaseIndex + 1) % 6;
                dur = CurrentPhaseDuration();
            }
        }

        private float CurrentPhaseDuration() => PhaseIndex switch
        {
            0 => GreenDuration,
            1 => YellowDuration,
            2 => AllRedDuration,
            3 => GreenDuration,
            4 => YellowDuration,
            _ => AllRedDuration
        };

        public SignalColor GetSignal(TrafficSignalAxis axis)
        {
            return axis switch
            {
                TrafficSignalAxis.NorthSouth => PhaseIndex switch
                {
                    0 => SignalColor.Green,
                    1 => SignalColor.Yellow,
                    _ => SignalColor.Red
                },
                _ => PhaseIndex switch
                {
                    3 => SignalColor.Green,
                    4 => SignalColor.Yellow,
                    _ => SignalColor.Red
                }
            };
        }
    }

    public sealed class WaypointLoopAgent
    {
        public Vec2 Position { get; private set; }
        public Vec2 Forward { get; private set; } = new Vec2(1f, 0f);
        public float CurrentSpeed { get; private set; }
        public float TargetSpeed { get; }
        public int CurrentIndex { get; private set; }
        public float TotalProgress { get; private set; }

        private readonly IReadOnlyList<Vec2> _waypoints;

        public WaypointLoopAgent(IReadOnlyList<Vec2> waypoints, int startIndex, float targetSpeed)
        {
            if (waypoints == null || waypoints.Count < 2)
                throw new ArgumentException("WaypointLoopAgent requires at least 2 waypoints.");
            _waypoints = waypoints;
            CurrentIndex = ((startIndex % waypoints.Count) + waypoints.Count) % waypoints.Count;
            TargetSpeed = MathF.Max(0.5f, targetSpeed);
            Position = _waypoints[CurrentIndex];
            int next = (CurrentIndex + 1) % _waypoints.Count;
            Forward = (_waypoints[next] - Position).Normalized;
        }

        public void Step(float dt, bool shouldYield)
        {
            if (dt <= 0f) return;
            float desired = shouldYield ? 0f : TargetSpeed;
            float rate = shouldYield ? 10f : 4.5f;
            float delta = desired - CurrentSpeed;
            float maxChange = rate * dt;
            CurrentSpeed += Math.Clamp(delta, -maxChange, maxChange);

            float moveDist = CurrentSpeed * dt;
            int guard = 0;
            while (moveDist > 1e-4f && guard < 16)
            {
                int nextIdx = (CurrentIndex + 1) % _waypoints.Count;
                Vec2 target = _waypoints[nextIdx];
                Vec2 toTarget = target - Position;
                float dist = toTarget.Length;
                if (dist <= moveDist)
                {
                    Position = target;
                    CurrentIndex = nextIdx;
                    moveDist -= dist;
                    TotalProgress += dist;
                }
                else
                {
                    Forward = toTarget * (1f / dist);
                    Position = Position + Forward * moveDist;
                    TotalProgress += moveDist;
                    moveDist = 0f;
                }
                guard++;
            }
        }
    }

    public static class TrafficRules
    {
        public static bool ShouldYieldForObstacle(Vec2 myPos, Vec2 myFwd, Vec2 otherPos, float minSafeDist = 7.5f)
        {
            Vec2 toOther = otherPos - myPos;
            float dist = toOther.Length;
            if (dist < 0.01f || dist > minSafeDist) return false;
            float dot = Vec2.Dot(myFwd.Normalized, toOther * (1f / dist));
            return dot > 0.72f;
        }

        public static bool ShouldStopAtSignal(Vec2 pos, Vec2 fwd, Vec2 stopLineCenter, SignalColor color, float detectDist = 7.0f)
        {
            if (color == SignalColor.Green) return false;
            Vec2 toLine = stopLineCenter - pos;
            float dist = toLine.Length;
            if (dist > detectDist || dist < 0.5f) return false;
            return Vec2.Dot(fwd.Normalized, toLine * (1f / dist)) > 0.75f;
        }
    }
}
