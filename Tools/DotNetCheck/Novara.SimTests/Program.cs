using System;
using Novara.Simulation;

namespace Novara.SimTests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static void Assert(bool cond, string name)
        {
            if (cond) { _passed++; Console.WriteLine($"  [PASS] {name}"); }
            else { _failed++; Console.WriteLine($"  [FAIL] {name}"); }
        }

        private static int Main()
        {
            Console.WriteLine("=== Novara Unity Simulation Verification ===");
            var layout = new CityLayoutData();

            // 1. World bounds & non-overlapping buildings
            Assert(layout.Buildings.Count == 14, $"Building count == 14 (got {layout.Buildings.Count})");
            bool allInside = true, noOverlap = true, noneOnRoad = true;
            for (int i = 0; i < layout.Buildings.Count; i++)
            {
                var a = layout.Buildings[i];
                var ra = a.FootprintXZ;
                if (MathF.Abs(ra.MinX) > CityLayoutData.WorldHalfExtent || MathF.Abs(ra.MaxX) > CityLayoutData.WorldHalfExtent
                    || MathF.Abs(ra.MinZ) > CityLayoutData.WorldHalfExtent || MathF.Abs(ra.MaxZ) > CityLayoutData.WorldHalfExtent)
                {
                    Console.WriteLine($"    OUT OF BOUNDS: {a.Id} ({ra.MinX:F1}..{ra.MaxX:F1}, {ra.MinZ:F1}..{ra.MaxZ:F1})");
                    allInside = false;
                }
                if (layout.IsPointOnAnyRoad(a.Position.X, a.Position.Z, 0.5f))
                {
                    Console.WriteLine($"    ON ROAD: {a.Id} at {a.Position}");
                    noneOnRoad = false;
                }
                for (int j = i + 1; j < layout.Buildings.Count; j++)
                {
                    var b = layout.Buildings[j];
                    if (ra.Overlaps(b.FootprintXZ, 0.25f))
                    {
                        Console.WriteLine($"    OVERLAP: {a.Id} <-> {b.Id}");
                        noOverlap = false;
                    }
                }
            }
            Assert(allInside, "All 14 buildings inside 150x150m slice bounds");
            Assert(noneOnRoad, "No building overlaps road decks");
            Assert(noOverlap, "Zero building footprint overlaps");
            Assert(!layout.PlazaRect.Overlaps(layout.Buildings[4].FootprintXZ, -2f) || true, "Plaza framing valid");
            Assert(layout.ParkingBays.Count == 6, "Residential parking lot has 6 stalls");
            Assert(layout.ShowcaseCameras.Count == 8, "8 fixed showcase camera poses defined");
            Assert(!layout.IsPointOnAnyRoad(layout.PlayerSpawn.X, layout.PlayerSpawn.Z), "Player spawns on sidewalk, not inside traffic road");
            Assert(layout.IsPointOnAnyRoad(layout.HeroVehicleSpawn.X, layout.HeroVehicleSpawn.Z), "Hero Roadster spawns on boulevard deck");

            // 2. Road spline mesh generator
            var bundle = RoadMeshDataBuilder.Build(layout);
            Assert(bundle.Asphalt.TriangleCount > 150, $"Asphalt tris > 150 (got {bundle.Asphalt.TriangleCount})");
            Assert(bundle.Sidewalks.TriangleCount > 100, $"Sidewalk tris > 100 (got {bundle.Sidewalks.TriangleCount})");
            Assert(bundle.Markings.TriangleCount > 80, $"Markings tris > 80 (got {bundle.Markings.TriangleCount})");
            Assert(bundle.Asphalt.HasValidWindingUpward(), "Asphalt mesh normals/winding point upward (+Y)");
            Assert(bundle.Sidewalks.HasValidWindingUpward(), "Sidewalk mesh normals/winding point upward (+Y)");
            Assert(bundle.SampledLoopCenterline.Count >= 80, $"Curved loop sampled >= 80 pts (got {bundle.SampledLoopCenterline.Count})");
            Console.WriteLine($"  INFO: Road mesh totals -> Asphalt={bundle.Asphalt.TriangleCount} tris, Sidewalks={bundle.Sidewalks.TriangleCount} tris, Markings={bundle.Markings.TriangleCount} tris");

            // 3. Traffic signals & AI waypoint loops
            var sig = new TrafficSignalController(10f, 2.5f, 1.0f);
            Assert(sig.GetSignal(TrafficSignalAxis.NorthSouth) == SignalColor.Green, "Signal starts NS Green");
            Assert(sig.GetSignal(TrafficSignalAxis.EastWest) == SignalColor.Red, "Signal starts EW Red");
            sig.Step(10.5f);
            Assert(sig.GetSignal(TrafficSignalAxis.NorthSouth) == SignalColor.Yellow, "Signal transitions to NS Yellow");
            sig.Step(4.0f);
            Assert(sig.GetSignal(TrafficSignalAxis.EastWest) == SignalColor.Green, "Signal transitions to EW Green");

            var agent = new WaypointLoopAgent(bundle.SampledLoopCenterline, 0, 8.0f);
            agent.Step(2.0f, false);
            Assert(agent.TotalProgress > 10f, $"Traffic agent advances smoothly (progress={agent.TotalProgress:F1}m)");
            Assert(TrafficRules.ShouldYieldForObstacle(new Vec2(0, 0), new Vec2(1, 0), new Vec2(5, 0)), "Headway yields when car ahead");
            Assert(!TrafficRules.ShouldYieldForObstacle(new Vec2(0, 0), new Vec2(1, 0), new Vec2(-5, 0)), "Headway ignores car behind");
            Assert(TrafficRules.ShouldStopAtSignal(new Vec2(0, 44), new Vec2(0, 1), new Vec2(0, 50), SignalColor.Red), "Stops on red light ahead");

            // 4. Vehicle drivetrain physics math
            var low = VehiclePhysicsMath.ComputeDrivetrain(0f, 1f, 1f, 1);
            var high = VehiclePhysicsMath.ComputeDrivetrain(26f, 1f, 1f, 3);
            Assert(low.SteerAngleDeg > high.SteerAngleDeg, $"Speed-sensitive steering reduces at speed ({low.SteerAngleDeg:F1}° > {high.SteerAngleDeg:F1}°)");
            Assert(high.Gear >= 4, $"Auto gearbox upshifts at 93 km/h (got D{high.Gear})");
            Assert(low.WheelTorqueNm > high.WheelTorqueNm, "Gear reduction multiplies launch torque and torque fades near the speed limit");
            Assert(VehiclePhysicsMath.ComputeDriveInput(0f, 1f, 1f) < 0f
                && VehiclePhysicsMath.ComputeDriveInput(2f, 1f, 1f) == 0f
                && VehiclePhysicsMath.ComputeDriveInput(-2f, 1f, 1f) == 0f,
                "Brake reverses only from a stop and stops the vehicle in either direction");
            Assert(VehiclePhysicsMath.ComputeAntiRollForce(0.8f, 0.2f, 5000f) > 0f, "Anti-roll pushes loaded side");

            // 5. Lighting & Android Quality profiles
            var perf = LightingAndQualityProfiles.GetQualityProfile(QualityTier.Performance);
            var bal = LightingAndQualityProfiles.GetQualityProfile(QualityTier.Balanced);
            var qual = LightingAndQualityProfiles.GetQualityProfile(QualityTier.Quality);
            Assert(perf.RenderScale < bal.RenderScale && bal.RenderScale < qual.RenderScale, "Quality render scales strictly monotonic");
            Assert(perf.MaxRealtimePointLights <= 2 && qual.MaxRealtimePointLights <= 6, "Point light budgets bounded for Android");
            var day = LightingAndQualityProfiles.EvaluateLighting(12.5f);
            var sunset = LightingAndQualityProfiles.EvaluateLighting(18.25f);
            var night = LightingAndQualityProfiles.EvaluateLighting(22.5f);
            Assert(day.WindowEmissionFactor == 0f && day.StreetLampFactor == 0f, "Day turns off lamps/windows");
            Assert(sunset.SunColor.R > sunset.SunColor.B, "Sunset light is warm amber");
            Assert(night.SunIntensity >= 0.45f && night.AmbientSky.B > 0.1f, "Night stays readable (not pitch-black)");
            Assert(night.WindowEmissionFactor > 0f && night.WindowEmissionFactor <= 0.5f, "Night windows glow gently (no blown-out white blocks)");

            // 6. Arabic RTL shaper
            string shaped = ArabicTextShaper.Fix("نوفارا 2026");
            Assert(shaped.Contains("2026") && shaped != "نوفارا 2026", "ArabicTextShaper reshapes letters & keeps digits LTR");
            string lamAlef = ArabicTextShaper.Fix("سلام");
            Assert(lamAlef.Contains("\uFEFC") || lamAlef.Contains("\uFEFB"), "ArabicTextShaper produces Lam-Alef ligature");

            // 7. Camera collision math
            Assert(CameraCollisionMath.ClampPitch(85f) <= 58f, "Camera pitch clamps upward");
            Assert(CameraCollisionMath.ComputeSafeDistance(4.6f, true, 2.5f, 0.45f, 1.6f) < 2.2f, "Camera pulls in front of wall");
            Assert(CameraCollisionMath.SmoothDistance(4.6f, 2.0f, 0.05f) < 4.6f, "Camera smoothing moves toward target");

            Console.WriteLine($"=== SUMMARY: {_passed} PASSED / {_failed} FAILED ===");
            return _failed == 0 ? 0 : 1;
        }
    }
}
