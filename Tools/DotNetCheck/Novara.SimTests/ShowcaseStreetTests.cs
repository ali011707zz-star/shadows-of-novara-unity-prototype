using System;
using System.Collections.Generic;
using Novara.Simulation;

namespace Novara.SimTests
{
    /// <summary>Deterministic checks for the showcase street dresser and the live dashboard raster.</summary>
    internal static class ShowcaseStreetTests
    {
        public static void Run(Action<bool, string> assert)
        {
            var line = new List<Vec2>
            {
                new Vec2(-80f, 100f),
                new Vec2(18f, 100f),
                new Vec2(160f, 100f)
            };

            var spec = new ShowcaseStreetSpec
            {
                RowHalfWidthM = 14f,
                SidewalkWidthM = 4f,
                LengthM = 210f,
                Seed = 20270101,
                MaxPlacements = 150,
                AvoidStationsM = new[] { 98f },
                AvoidRadiusM = 12f
            };

            List<StreetPropPlacement> plan = ShowcaseStreetPlan.Build(line, spec);
            assert(plan.Count > 40, $"Showcase street plan places a full set of props ({plan.Count} placements)");
            assert(plan.Count <= spec.MaxPlacements, $"Showcase street plan respects MaxPlacements ({plan.Count} <= {spec.MaxPlacements})");

            List<StreetPropPlacement> again = ShowcaseStreetPlan.Build(line, spec);
            bool same = plan.Count == again.Count;
            for (int i = 0; same && i < plan.Count; i++)
                same = MathF.Abs(plan[i].X - again[i].X) < 1e-4f && MathF.Abs(plan[i].Z - again[i].Z) < 1e-4f
                    && plan[i].Kind == again[i].Kind;
            assert(same, "Showcase street plan is deterministic for the same seed");

            float roadHalf = spec.RowHalfWidthM - spec.SidewalkWidthM;
            bool onSidewalk = true;
            bool sorted = true;
            bool clearOfJunction = true;
            for (int i = 0; i < plan.Count; i++)
            {
                float lateral = MathF.Abs(plan[i].LateralOffsetM);
                if (lateral < roadHalf + 0.2f || lateral > spec.RowHalfWidthM - 0.1f) onSidewalk = false;
                if (i > 0 && plan[i].StationM < plan[i - 1].StationM) sorted = false;
                if (MathF.Abs(plan[i].StationM - 98f) <= spec.AvoidRadiusM) clearOfJunction = false;
            }
            assert(onSidewalk, "Every prop sits inside the sidewalk band, never on the asphalt");
            assert(sorted, "Prop stations are ordered along the street");
            assert(clearOfJunction, "No prop lands inside the junction exclusion radius");

            int leftLamps = 0, rightLamps = 0;
            int palms = 0, bollards = 0, shelters = 0;
            for (int i = 0; i < plan.Count; i++)
            {
                switch (plan[i].Kind)
                {
                    case PropKind.LampStreet: if (plan[i].Side > 0) rightLamps++; else leftLamps++; break;
                    case PropKind.DatePalm: palms++; break;
                    case PropKind.Bollard: bollards++; break;
                    case PropKind.BusShelter: shelters++; break;
                }
            }
            assert(Math.Abs(leftLamps - rightLamps) <= 1 && leftLamps > 3, $"Street lamps alternate both sides ({leftLamps} left / {rightLamps} right)");
            assert(palms >= 6, $"Palms line the corridor ({palms})");
            assert(bollards >= 20, $"Bollards trace the curb ({bollards})");
            assert(shelters == 1, $"Exactly one bus shelter on the showcase street ({shelters})");

            bool sampled = ShowcaseStreetPlan.Sample(line, new[] { 0f, 98f, 240f }, 98f, out Vec2 mid, out Vec2 dir);
            assert(sampled && MathF.Abs(mid.X - 18f) < 0.01f && MathF.Abs(mid.Y - 100f) < 0.01f,
                "Polyline sampling returns the exact junction point");
            assert(MathF.Abs(dir.X - 1f) < 0.01f, "Polyline direction points east along the boulevard");

            // Building variety
            var classes = new HashSet<int>();
            float minScale = 99f, maxScale = 0f;
            bool stable = true;
            for (int i = 0; i < 24; i++)
            {
                BuildingVariant v = BuildingVarietyPlan.For(1034, i);
                BuildingVariant v2 = BuildingVarietyPlan.For(1034, i);
                if (v.HeightScale != v2.HeightScale || v.FacadeClass != v2.FacadeClass) stable = false;
                classes.Add(v.FacadeClass);
                minScale = MathF.Min(minScale, v.HeightScale);
                maxScale = MathF.Max(maxScale, v.HeightScale);
            }
            assert(stable, "Building variety is deterministic per seed + index");
            assert(classes.Count >= 3, $"Buildings mix at least 3 facade families ({classes.Count})");
            assert(minScale >= 0.84f && maxScale <= 1.26f && maxScale - minScale > 0.25f,
                $"Building heights vary within bounds ({minScale:F2}..{maxScale:F2})");

            // Live dashboard raster
            DashboardScreenRaster.MapUvRectToPixels(0.5f, 1f, 0.5f, 1f, 64, 64, out int x0, out int y0, out int x1, out int y1);
            assert(x0 == 32 && y0 == 32 && x1 == 63 && y1 == 63, $"UV rect maps to the expected pixel window ({x0},{y0})-({x1},{y1})");

            byte[] full = DashboardScreenRaster.RenderSpeedPanel(88, 3, false, 128, 64, 0f, 1f, 0f, 1f);
            assert(full.Length == 128 * 64 * 4, "Dashboard raster returns a full RGBA32 buffer");

            byte[] zero = DashboardScreenRaster.RenderSpeedPanel(0, 1, false, 128, 64, 0f, 1f, 0f, 1f);
            int diff = 0, bright = 0;
            for (int i = 0; i < full.Length; i += 4)
            {
                if (full[i] != zero[i] || full[i + 1] != zero[i + 1]) diff++;
                if (full[i] > 200 && full[i + 1] > 200) bright++;
            }
            assert(diff > 50, $"Dashboard redraws when speed changes ({diff} pixels differ between 0 and 88 km/h)");
            assert(bright > 100, $"Dashboard draws readable bright digits ({bright} bright pixels)");

            byte[] quarter = DashboardScreenRaster.RenderSpeedPanel(42, 2, false, 64, 64, 0.5f, 1f, 0.5f, 1f);
            bool outsideDark = true;
            int outsideBright = 0;
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int i = (y * 64 + x) * 4;
                    if (quarter[i] != 9 || quarter[i + 1] != 13 || quarter[i + 2] != 20) outsideDark = false;
                    if (quarter[i] > 200) outsideBright++;
                }
            }
            assert(outsideDark, "Dashboard only paints inside the UV window the screen mesh samples");
            assert(outsideBright == 0, "No readout pixels leak outside the UV window");

            byte[] tiny = DashboardScreenRaster.RenderSpeedPanel(7, 1, false, 32, 16, 0.9f, 0.91f, 0.9f, 0.91f);
            int tinyBright = 0;
            for (int i = 0; i < tiny.Length; i += 4) if (tiny[i] > 200) tinyBright++;
            assert(tinyBright > 0, "Degenerate UV window falls back to a full-panel readout");
            assert(DashboardScreenRaster.GearText(0, false) == "N" && DashboardScreenRaster.GearText(2, false) == "2"
                && DashboardScreenRaster.GearText(2, true) == "R", "Gear badge shows N / gear / R");
        }
    }
}
