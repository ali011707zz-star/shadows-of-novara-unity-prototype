using System;
using System.Collections.Generic;

namespace Novara.Simulation
{
    /// <summary>One deterministic prop station along a showcase street corridor.</summary>
    public readonly struct StreetPropPlacement
    {
        public readonly PropKind Kind;
        public readonly float X;
        public readonly float Z;
        public readonly float YawDeg;
        public readonly float HeightM;
        public readonly int Side;
        public readonly float StationM;
        public readonly float LateralOffsetM;

        public StreetPropPlacement(PropKind kind, float x, float z, float yawDeg, float heightM,
            int side, float stationM, float lateralOffsetM)
        {
            Kind = kind;
            X = x;
            Z = z;
            YawDeg = yawDeg;
            HeightM = heightM;
            Side = side;
            StationM = stationM;
            LateralOffsetM = lateralOffsetM;
        }
    }

    /// <summary>Rules for dressing one street corridor. Distances are meters from the road centerline.</summary>
    public sealed class ShowcaseStreetSpec
    {
        public float RowHalfWidthM = 14f;
        public float SidewalkWidthM = 4f;
        public float LengthM = 220f;
        public int Seed = 20270101;

        public float LampSpacingM = 18f;
        public float PalmSpacingM = 16f;
        public float BenchSpacingM = 30f;
        public float BollardSpacingM = 7f;
        public float PlanterSpacingM = 24f;
        public float BinSpacingM = 45f;
        public float HydrantSpacingM = 55f;
        public float ShelterStationFraction = 0.45f;

        public float CurbInsetM = 1.0f;
        public float BackInsetM = 3.1f;
        public float[] AvoidStationsM = Array.Empty<float>();
        public float AvoidRadiusM = 12f;
        public int MaxPlacements = 320;

        public float RoadHalfWidthM => MathF.Max(1f, RowHalfWidthM - SidewalkWidthM);
        public float CurbOffsetM => MathF.Min(RowHalfWidthM - 0.4f, RoadHalfWidthM + CurbInsetM);
        public float BackOffsetM => MathF.Min(RowHalfWidthM - 0.5f, RoadHalfWidthM + BackInsetM);
    }

    /// <summary>
    /// Pure C# street dressing planner: no UnityEngine dependency, so it runs in `dotnet` tests.
    /// Produces lamp, palm, bench, bollard, planter, bin, hydrant and shelter stations along a
    /// centerline polyline, all kept inside the sidewalk band and clear of intersections.
    /// </summary>
    public static class ShowcaseStreetPlan
    {
        private const float DegRad = 180f / MathF.PI;

        public static List<StreetPropPlacement> Build(IReadOnlyList<Vec2> centerline, ShowcaseStreetSpec spec)
        {
            var result = new List<StreetPropPlacement>();
            if (centerline == null || centerline.Count < 2 || spec == null) return result;

            var cumulative = new float[centerline.Count];
            for (int i = 1; i < centerline.Count; i++)
            {
                Vec2 d = centerline[i] - centerline[i - 1];
                cumulative[i] = cumulative[i - 1] + d.Length;
            }

            float total = cumulative[centerline.Count - 1];
            float limit = MathF.Min(spec.LengthM, total);
            if (limit <= 1f) return result;

            int index = 0;
            AddSeries(result, centerline, cumulative, spec, limit, ref index,
                PropKind.LampStreet, 4f, spec.LampSpacingM, 0, spec.CurbOffsetM, 7.6f, 0f, true);
            AddSeries(result, centerline, cumulative, spec, limit, ref index,
                PropKind.DatePalm, 12f, spec.PalmSpacingM, 1, spec.BackOffsetM, 8.2f, 1.4f, true);
            AddSeries(result, centerline, cumulative, spec, limit, ref index,
                PropKind.BenchModern, 20f, spec.BenchSpacingM, 2, spec.BackOffsetM - 0.5f, 0.92f, 0f, true);
            AddSeries(result, centerline, cumulative, spec, limit, ref index,
                PropKind.PlanterBox, 26f, spec.PlanterSpacingM, 1, spec.BackOffsetM - 0.9f, 0.85f, 0f, true);
            AddSeries(result, centerline, cumulative, spec, limit, ref index,
                PropKind.Bollard, 2f, spec.BollardSpacingM, 0, spec.CurbOffsetM - 0.35f, 0.9f, 0f, false);
            AddSeries(result, centerline, cumulative, spec, limit, ref index,
                PropKind.TrashBin, 34f, spec.BinSpacingM, 2, spec.CurbOffsetM + 0.6f, 1.05f, 0f, true);
            AddSeries(result, centerline, cumulative, spec, limit, ref index,
                PropKind.Hydrant, 16f, spec.HydrantSpacingM, 2, spec.CurbOffsetM + 0.2f, 0.85f, 0f, true);

            // Walk a few candidate stations so the shelter still appears when the preferred spot
            // happens to fall inside a junction exclusion zone.
            float preferred = Math.Clamp(spec.ShelterStationFraction, 0.1f, 0.9f);
            float[] shelterFractions = { preferred, 0.60f, 0.30f, 0.75f, 0.15f, 0.85f };
            for (int i = 0; i < shelterFractions.Length; i++)
            {
                float shelterStation = limit * shelterFractions[i];
                if (IsAvoided(shelterStation, spec)) continue;
                int before = result.Count;
                TryAdd(result, centerline, cumulative, spec, shelterStation,
                    PropKind.BusShelter, 1, spec.CurbOffsetM + 0.7f, 3.1f, 0f, 0);
                if (result.Count > before) break;
            }

            result.Sort((a, b) => a.StationM.CompareTo(b.StationM));
            return result;
        }

        private static void AddSeries(List<StreetPropPlacement> result, IReadOnlyList<Vec2> line,
            float[] cumulative, ShowcaseStreetSpec spec, float limit, ref int index,
            PropKind kind, float startM, float spacingM, int sidePattern, float lateralM,
            float baseHeightM, float heightJitterM, bool jitterAlongStreet)
        {
            if (spacingM <= 0.5f) return;
            int guard = 0;
            for (float s = startM; s <= limit && guard < 512; s += spacingM, guard++)
            {
                int i = index++;
                int startSide = sidePattern < 0 ? -1 : 1;
                int side = (i % 2 == 0) ? startSide : -startSide;
                float station = s;
                if (jitterAlongStreet) station += (Hash01(spec.Seed, i * 31 + (int)kind) - 0.5f) * 1.2f;
                float height = baseHeightM + (Hash01(spec.Seed, i * 17 + (int)kind) - 0.5f) * 2f * heightJitterM;
                TryAdd(result, line, cumulative, spec, station, kind, side, lateralM, height, 0f, i);
            }
        }

        private static void TryAdd(List<StreetPropPlacement> result, IReadOnlyList<Vec2> line, float[] cumulative,
            ShowcaseStreetSpec spec, float station, PropKind kind, int side, float lateralM,
            float heightM, float heightJitterM, int salt)
        {
            if (result.Count >= spec.MaxPlacements) return;
            if (station < 1f || IsAvoided(station, spec)) return;
            if (!Sample(line, cumulative, station, out Vec2 pos, out Vec2 dir)) return;

            Vec2 normal = new Vec2(-dir.Y, dir.X);
            float lateral = lateralM * side;
            Vec2 placed = pos + normal * lateral;
            Vec2 facing = normal * (-side);
            float yaw = MathF.Atan2(facing.X, facing.Y) * DegRad;
            float h = heightM + (heightJitterM > 0f ? (Hash01(spec.Seed, salt * 7 + 3) - 0.5f) * 2f * heightJitterM : 0f);
            result.Add(new StreetPropPlacement(kind, placed.X, placed.Y, yaw, h, side, station, lateral));
        }

        private static bool IsAvoided(float station, ShowcaseStreetSpec spec)
        {
            if (spec.AvoidStationsM == null) return false;
            for (int i = 0; i < spec.AvoidStationsM.Length; i++)
                if (MathF.Abs(station - spec.AvoidStationsM[i]) <= spec.AvoidRadiusM) return true;
            return false;
        }

        public static bool Sample(IReadOnlyList<Vec2> line, float[] cumulative, float station,
            out Vec2 pos, out Vec2 dir)
        {
            pos = line[0];
            dir = new Vec2(0f, 1f);
            if (line == null || cumulative == null || line.Count < 2) return false;
            float total = cumulative[line.Count - 1];
            if (station < 0f || station > total) return false;

            for (int i = 1; i < line.Count; i++)
            {
                if (cumulative[i] < station) continue;
                float segLen = cumulative[i] - cumulative[i - 1];
                if (segLen <= 1e-4f) { pos = line[i]; dir = new Vec2(0f, 1f); return true; }
                float t = (station - cumulative[i - 1]) / segLen;
                pos = line[i - 1] + (line[i] - line[i - 1]) * t;
                dir = (line[i] - line[i - 1]).Normalized;
                return true;
            }

            Vec2 lastDir = (line[line.Count - 1] - line[line.Count - 2]).Normalized;
            pos = line[line.Count - 1];
            dir = lastDir;
            return true;
        }

        /// <summary>Deterministic [0,1) hash so the same seed always dresses the same street.</summary>
        public static float Hash01(int seed, int index)
        {
            unchecked
            {
                uint h = (uint)(seed * 73856093) ^ (uint)(index * 19349663);
                h ^= h >> 13;
                h *= 1274126177u;
                h ^= h >> 16;
                return (h & 0x00FFFFFF) / 16777216f;
            }
        }
    }

    public readonly struct BuildingVariant
    {
        public readonly float HeightScale;
        public readonly int FacadeClass;
        public readonly int ParapetStyle;
        public readonly int RoofClutter;
        public readonly bool HasShopBand;
        public readonly float ShopBandM;

        public BuildingVariant(float heightScale, int facadeClass, int parapetStyle, int roofClutter,
            bool hasShopBand, float shopBandM)
        {
            HeightScale = heightScale;
            FacadeClass = facadeClass;
            ParapetStyle = parapetStyle;
            RoofClutter = roofClutter;
            HasShopBand = hasShopBand;
            ShopBandM = shopBandM;
        }
    }

    /// <summary>Deterministic per-building variety so a street never repeats one silhouette.</summary>
    public static class BuildingVarietyPlan
    {
        public static BuildingVariant For(int seed, int index)
        {
            float h = ShowcaseStreetPlan.Hash01(seed, index * 3 + 1);
            float f = ShowcaseStreetPlan.Hash01(seed, index * 3 + 2);
            float r = ShowcaseStreetPlan.Hash01(seed, index * 3 + 3);

            float heightScale = 0.84f + h * 0.42f;
            int facadeClass = (int)(f * 4f) & 3;
            int parapetStyle = (int)(r * 4f) & 3;
            int roofClutter = (int)(ShowcaseStreetPlan.Hash01(seed, index * 5 + 4) * 4f) & 3;
            bool shopBand = ShowcaseStreetPlan.Hash01(seed, index * 5 + 5) > 0.45f;
            float shopBandM = 4.2f + ShowcaseStreetPlan.Hash01(seed, index * 7 + 6) * 1.8f;
            return new BuildingVariant(heightScale, facadeClass, parapetStyle, roofClutter, shopBand, shopBandM);
        }
    }
}
