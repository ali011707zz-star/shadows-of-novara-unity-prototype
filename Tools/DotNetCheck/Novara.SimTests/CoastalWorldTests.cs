using System;
using Novara.Adventure;

namespace Novara.SimTests
{
    internal static class CoastalWorldTests
    {
        public static void Run(Action<bool, string> assert)
        {
            Console.WriteLine("  --- Port Novara Coastal Adventure World Math ---");

            // 1. Flat sculpted terraces (quay, old town, piazza)
            float qCenter = CoastalWorldMath.SampleHeight(0f, 2f);
            float qSpawn = CoastalWorldMath.SampleHeight(CoastalWorldMath.PlayerSpawnX, CoastalWorldMath.PlayerSpawnZ);
            assert(MathF.Abs(qCenter - CoastalWorldMath.QuayY) < 0.15f, $"Harbor quay shelf flat at {CoastalWorldMath.QuayY}m (got {qCenter:F2}m)");
            assert(MathF.Abs(qSpawn - CoastalWorldMath.QuayY) < 0.25f, $"Player spawn on dry quay ({qSpawn:F2}m)");

            float otCenter = CoastalWorldMath.SampleHeight(0f, 44f);
            assert(MathF.Abs(otCenter - CoastalWorldMath.OldTownY) < 0.25f, $"Old Town terrace flat at {CoastalWorldMath.OldTownY}m (got {otCenter:F2}m)");

            float pzCenter = CoastalWorldMath.SampleHeight(0f, 92f);
            assert(MathF.Abs(pzCenter - CoastalWorldMath.PiazzaY) < 0.25f, $"Campanile Piazza terrace flat at {CoastalWorldMath.PiazzaY}m (got {pzCenter:F2}m)");

            // 2. Navigable harbor basin, pier water depth & tidal inlet under Stone Arch Bridge
            float boatBed = CoastalWorldMath.SampleHeight(CoastalWorldMath.HeroBoatX, CoastalWorldMath.HeroBoatZ);
            assert(boatBed < -1.5f, $"Hero Sailboat moored over deep navigable water (seabed={boatBed:F2}m)");
            float inletBed = CoastalWorldMath.SampleHeight(-70f, -8f);
            assert(inletBed < -0.5f, $"Tidal inlet under Stone Arch Bridge contains water (seabed={inletBed:F2}m)");

            // 3. Offshore islands exist above sea level for sailing adventures!
            assert(CoastalWorldMath.SampleHeight(18f, -122f) > 5.0f, "Pine Island rises above sea level");
            assert(CoastalWorldMath.SampleHeight(122f, -138f) > 8.0f, "Sea Stack Reef island rises above sea level");
            assert(CoastalWorldMath.SampleHeight(-104f, -136f) > 3.0f, "West Sandbar Atoll rises above sea level");

            // 4. Headland landmarks & encircling mountains
            assert(MathF.Abs(CoastalWorldMath.SampleHeight(112f, -26f) - CoastalWorldMath.LighthouseY) < 0.5f, "Lighthouse headland plateau grounded");
            assert(MathF.Abs(CoastalWorldMath.SampleHeight(-132f, -28f) - CoastalWorldMath.WatchtowerY) < 0.5f, "Watchtower cliff plateau grounded");
            assert(CoastalWorldMath.SampleHeight(0f, 450f) > 45f, "North amphitheater mountains frame horizon");

            // 5. Shore depth & wave formula bounds (zero NaN / infinite values)
            bool depthBounded = true, noNan = true;
            for (int z = -200; z <= 200; z += 40)
            {
                for (int x = -200; x <= 200; x += 40)
                {
                    float h = CoastalWorldMath.SampleHeight(x, z);
                    float d = CoastalWorldMath.SampleShoreDepth01(x, z);
                    float w = CoastalWorldMath.SampleWaveHeight(x, z, 12.3f, d);
                    if (float.IsNaN(h) || float.IsInfinity(h) || float.IsNaN(w) || float.IsInfinity(w)) noNan = false;
                    if (d < 0f || d > 1f) depthBounded = false;
                }
            }
            assert(noNan, "Heightfield & wave formulas produce zero NaN/Inf across 400x400m core");
            assert(depthBounded, "Shore depth normalized strictly within [0..1]");
            assert(CoastalWorldMath.SampleShoreDepth01(0f, 5f) == 0f, "Land returns 0 shore depth");
            assert(CoastalWorldMath.SampleShoreDepth01(0f, -350f) > 0.9f, "Open sea returns deep water factor (>0.9)");

            float wShallow = MathF.Abs(CoastalWorldMath.SampleWaveHeight(10f, -15f, 1.5f, 0.0f));
            float wDeepMax = 0f;
            for (float t = 0f; t < 10f; t += 0.2f)
                wDeepMax = MathF.Max(wDeepMax, MathF.Abs(CoastalWorldMath.SampleWaveHeight(10f, -200f, t, 1.0f)));
            assert(wDeepMax > CoastalWorldMath.DefaultWaveHeight * 0.7f && wShallow <= CoastalWorldMath.DefaultWaveHeight * 0.30f,
                $"Waves calm near shore & swell offshore (deepMax={wDeepMax:F2}m, shallowSample={wShallow:F2}m)");

            // 6. Terraced town buildings (count, grounding, zero footprint overlap, clear of player spawn & main pier)
            var houses = CoastalWorldMath.BuildTownLayout();
            assert(houses.Length == 38, $"Mediterranean town has 38 buildings (got {houses.Length})");
            bool grounded = true, noHouseOverlap = true, spawnClear = true, pierClear = true;
            for (int i = 0; i < houses.Length; i++)
            {
                var a = houses[i];
                float th = CoastalWorldMath.SampleHeight(a.X, a.Z);
                if (MathF.Abs(th - a.BaseY) > 1.8f)
                {
                    Console.WriteLine($"    GROUNDING WARN: {a.Id} base={a.BaseY:F2} terrain={th:F2}");
                    grounded = false;
                }
                if (MathF.Abs(a.X - CoastalWorldMath.PlayerSpawnX) < a.Width * 0.5f + 2f &&
                    MathF.Abs(a.Z - CoastalWorldMath.PlayerSpawnZ) < a.Depth * 0.5f + 2f)
                    spawnClear = false;
                if (a.Z - a.Depth * 0.5f < CoastalWorldMath.MainPierStartZ + 2f &&
                    MathF.Abs(a.X - CoastalWorldMath.MainPierX) < 3.5f)
                    pierClear = false;

                for (int j = i + 1; j < houses.Length; j++)
                {
                    var b = houses[j];
                    float dx = MathF.Abs(a.X - b.X);
                    float dz = MathF.Abs(a.Z - b.Z);
                    // Conservative axis-aligned overlap check (accounts for rotated corner boxes lightly)
                    float ox = (a.Width + b.Width) * 0.44f - dx;
                    float oz = (a.Depth + b.Depth) * 0.44f - dz;
                    if (ox > 0.2f && oz > 0.2f)
                    {
                        Console.WriteLine($"    HOUSE OVERLAP: {a.Id} ({a.X},{a.Z}) <-> {b.Id} ({b.X},{b.Z})");
                        noHouseOverlap = false;
                    }
                }
            }
            assert(grounded, "All 38 buildings grounded onto sculpted town terraces");
            assert(noHouseOverlap, "Zero overlapping building footprints");
            assert(spawnClear, "Player spawn clear of all building footprints");
            assert(pierClear, "Main boat pier corridor clear of buildings");

            // 7. Landmarks & path masks
            var lms = CoastalWorldMath.BuildLandmarks();
            assert(lms.Length == 4, $"4 coastal landmarks defined (got {lms.Length})");
            var quayMask = CoastalWorldMath.SamplePathMask(0f, 0f);
            assert(quayMask.Cobble > 0.8f, "Harbor quay painted as cobblestone promenade");
        }
    }
}
