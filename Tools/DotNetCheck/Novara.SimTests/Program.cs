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
            Console.WriteLine("=== Novara Unity 1.2x1.2 km Modular City Simulation Verification ===");
            var layout = new CityLayoutData();

            // 1. World bounds, modular district density & non-overlapping buildings
            Assert(CityLayoutData.WorldHalfExtent >= 600f, $"WorldHalfExtent == 600m (1.2x1.2 km, got {CityLayoutData.WorldHalfExtent})");
            Assert(layout.Buildings.Count >= 60, $"Modular city has >= 60 buildings (got {layout.Buildings.Count})");
            Assert(layout.Roads.Count >= 12, $"City has >= 12 roads including ring highway & roundabouts (got {layout.Roads.Count})");
            Assert(layout.Parks.Count >= 3, $"City has >= 3 green parks (got {layout.Parks.Count})");

            bool allInside = true, noOverlap = true, noneOnRoad = true, noneInSeaOrBeach = true;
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
                if (ra.Overlaps(layout.SeaRect, 0.1f) || ra.Overlaps(layout.BeachRect, 0.1f))
                {
                    Console.WriteLine($"    IN SEA/BEACH: {a.Id} at {a.Position}");
                    noneInSeaOrBeach = false;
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
            Assert(allInside, $"All {layout.Buildings.Count} buildings inside 1.2x1.2 km bounds");
            Assert(noneOnRoad, "No building overlaps road decks or roundabouts");
            Assert(noneInSeaOrBeach, "No building overlaps beach or sea");
            Assert(noOverlap, "Zero building footprint overlaps");
            Assert(layout.ParkingBays.Count >= 6, $"Parking lot has >= 6 stalls (got {layout.ParkingBays.Count})");
            Assert(layout.ShowcaseCameras.Count == 8, "8 fixed showcase camera poses defined");
            Assert(layout.PedestrianSidewalkRoutes.Count >= 5, $"Multi-district pedestrian routes >= 5 (got {layout.PedestrianSidewalkRoutes.Count})");
            Assert(!layout.IsPointOnAnyRoad(layout.PlayerSpawn.X, layout.PlayerSpawn.Z), "Player spawns on sidewalk, not inside traffic road");
            Assert(layout.IsPointOnAnyRoad(layout.HeroVehicleSpawn.X, layout.HeroVehicleSpawn.Z), "Hero Roadster spawns on boulevard deck");

            // 1b. District & Sector spatial partitioning
            Assert(layout.GetDistrictAt(70f, 70f) == DistrictId.Downtown, "NE core maps to Downtown");
            Assert(layout.GetDistrictAt(380f, 0f) == DistrictId.MarinaCorniche, "East coast maps to MarinaCorniche");
            Assert(layout.GetDistrictAt(-360f, 180f) == DistrictId.SuburbanHills, "West hills map to SuburbanHills");
            Assert(layout.GetDistrictAt(0f, -340f) == DistrictId.IndustrialPort, "South industrial zone maps to IndustrialPort");
            Assert(!string.IsNullOrEmpty(CityLayoutData.GetDistrictArabicName(DistrictId.MarinaCorniche)), "Arabic district names defined");
            var sc = CityLayoutData.WorldToSector(250f, -250f);
            Assert(sc.X == 1 && sc.Z == -2, $"Sector coord mapping accurate (got {sc})");

            // 2. Road spline mesh generator (Arterials, Avenues, Curved Loop, Roundabouts, Outer Ring Highway)
            var bundle = RoadMeshDataBuilder.Build(layout);
            Assert(bundle.Asphalt.TriangleCount > 800, $"Asphalt tris > 800 (got {bundle.Asphalt.TriangleCount})");
            Assert(bundle.Sidewalks.TriangleCount > 400, $"Sidewalk tris > 400 (got {bundle.Sidewalks.TriangleCount})");
            Assert(bundle.Markings.TriangleCount > 300, $"Markings tris > 300 (got {bundle.Markings.TriangleCount})");
            Assert(bundle.Asphalt.HasValidWindingUpward(), "Asphalt mesh normals/winding point upward (+Y)");
            Assert(bundle.Sidewalks.HasValidWindingUpward(), "Sidewalk mesh normals/winding point upward (+Y)");
            Assert(bundle.SampledLoopCenterline.Count >= 80, $"Inner loop sampled >= 80 pts (got {bundle.SampledLoopCenterline.Count})");
            Assert(bundle.SampledOuterRingCenterline.Count >= 80, $"Outer highway ring sampled >= 80 pts (got {bundle.SampledOuterRingCenterline.Count})");
            Assert(bundle.SampledTrafficRoutes.Count >= 3, $"Multi-district traffic routes >= 3 (got {bundle.SampledTrafficRoutes.Count})");
            Console.WriteLine($"  INFO: Road mesh totals -> Asphalt={bundle.Asphalt.TriangleCount} tris, Sidewalks={bundle.Sidewalks.TriangleCount} tris, Markings={bundle.Markings.TriangleCount} tris");

            // 3. Traffic signals & AI waypoint loops
            var sig = new TrafficSignalController(10f, 2.5f, 1.0f);
            Assert(sig.GetSignal(TrafficSignalAxis.NorthSouth) == SignalColor.Green, "Signal starts NS Green");
            Assert(sig.GetSignal(TrafficSignalAxis.EastWest) == SignalColor.Red, "Signal starts EW Red");
            sig.Step(10.5f);
            Assert(sig.GetSignal(TrafficSignalAxis.NorthSouth) == SignalColor.Yellow, "Signal transitions to NS Yellow");
            sig.Step(4.0f);
            Assert(sig.GetSignal(TrafficSignalAxis.EastWest) == SignalColor.Green, "Signal transitions to EW Green");

            var agent = new WaypointLoopAgent(bundle.SampledOuterRingCenterline, 0, 15.0f);
            agent.Step(2.0f, false);
            Assert(agent.TotalProgress > 20f, $"Highway traffic agent advances smoothly (progress={agent.TotalProgress:F1}m)");
            Assert(TrafficRules.ShouldYieldForObstacle(new Vec2(0, 0), new Vec2(1, 0), new Vec2(5, 0)), "Headway yields when car ahead");
            Assert(!TrafficRules.ShouldYieldForObstacle(new Vec2(0, 0), new Vec2(1, 0), new Vec2(-5, 0)), "Headway ignores car behind");
            Assert(TrafficRules.ShouldStopAtSignal(new Vec2(0, 138), new Vec2(0, 1), new Vec2(0, 145), SignalColor.Red), "Stops on red light ahead");

            // 4. Upgraded Vehicle drivetrain physics math (sporty launch + 165 km/h top speed)
            var launch = VehiclePhysicsMath.ComputeDrivetrain(0f, 1f, 1f, 1, 2100f, 3600f, 165f);
            var cruise = VehiclePhysicsMath.ComputeDrivetrain(28f, 1f, 1f, 3, 2100f, 3600f, 165f);
            var topEnd = VehiclePhysicsMath.ComputeDrivetrain(42f, 1f, 0f, 5, 2100f, 3600f, 165f);
            Assert(launch.MotorTorqueNm >= 1800f, $"1st-gear wheel torque is punchy >= 1800 Nm (got {launch.MotorTorqueNm:F0} Nm)");
            Assert(launch.SteerAngleDeg > cruise.SteerAngleDeg, $"Speed-sensitive steering reduces at speed ({launch.SteerAngleDeg:F1}° > {cruise.SteerAngleDeg:F1}°)");
            Assert(cruise.Gear >= 4, $"Auto gearbox upshifts by 100 km/h (got D{cruise.Gear})");
            Assert(topEnd.MotorTorqueNm > 400f, $"Still pulls cleanly at 151 km/h toward 165 km/h cap (torque={topEnd.MotorTorqueNm:F0} Nm)");
            Assert(VehiclePhysicsMath.ComputeAntiRollForce(0.8f, 0.2f, 6200f) > 0f, "Anti-roll pushes loaded side");

            // 5. Lighting & Android Quality profiles + Sector Streaming Radius
            var perf = LightingAndQualityProfiles.GetQualityProfile(QualityTier.Performance);
            var bal = LightingAndQualityProfiles.GetQualityProfile(QualityTier.Balanced);
            var qual = LightingAndQualityProfiles.GetQualityProfile(QualityTier.Quality);
            Assert(perf.RenderScale < bal.RenderScale && bal.RenderScale < qual.RenderScale, "Quality render scales strictly monotonic");
            Assert(perf.SectorActiveRadius < bal.SectorActiveRadius && bal.SectorActiveRadius < qual.SectorActiveRadius, "Sector streaming radii monotonic");
            Assert(perf.MaxRealtimePointLights <= 2 && qual.MaxRealtimePointLights <= 6, "Point light budgets bounded for Android");
            var day = LightingAndQualityProfiles.EvaluateLighting(15.5f);
            var sunset = LightingAndQualityProfiles.EvaluateLighting(18.25f);
            var night = LightingAndQualityProfiles.EvaluateLighting(22.5f);
            Assert(day.WindowEmissionFactor == 0f && day.StreetLampFactor == 0f, "Day turns off lamps/windows");
            Assert(day.SunIntensity >= 1.4f && day.SunIntensity <= 1.85f, $"Golden afternoon sun intensity balanced (got {day.SunIntensity:F2})");
            Assert(sunset.SunColor.R > sunset.SunColor.B, "Sunset light is warm amber");
            Assert(night.SunIntensity >= 0.45f && night.AmbientSky.B > 0.1f, "Night stays readable (not pitch-black)");
            Assert(night.WindowEmissionFactor > 0f && night.WindowEmissionFactor <= 0.5f, "Night windows glow gently (no blown-out white blocks)");

            // 6. Arabic RTL shaper
            string shaped = ArabicTextShaper.Fix("نوفارا 2026");
            Assert(shaped.Contains("2026") && shaped != "نوفارا 2026", "ArabicTextShaper reshapes letters & keeps digits LTR");
            string lamAlef = ArabicTextShaper.Fix("سلام");
            Assert(lamAlef.Contains("ﻼ") || lamAlef.Contains("ﻻ"), "ArabicTextShaper produces Lam-Alef ligature");

            // 7. Camera collision math
            Assert(CameraCollisionMath.ClampPitch(85f) <= 58f, "Camera pitch clamps upward");
            Assert(CameraCollisionMath.ComputeSafeDistance(4.6f, true, 2.5f, 0.45f, 1.6f) < 2.2f, "Camera pulls in front of wall");
            Assert(CameraCollisionMath.SmoothDistance(4.6f, 2.0f, 0.05f) < 4.6f, "Camera smoothing moves toward target");

            Console.WriteLine($"=== SUMMARY: {_passed} PASSED / {_failed} FAILED ===");
            return _failed == 0 ? 0 : 1;
        }
    }
}
