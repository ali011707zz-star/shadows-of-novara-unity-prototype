using System;
using System.Collections.Generic;
using Novara.CityData;

namespace Novara.CityValidator
{
    public static class CityDataLevel1Validator
    {
        public static void Run(CityManifestDto manifest, CityChunkDto[] chunks, ValidationReport report)
        {
            if (manifest == null || manifest.world == null)
            {
                report.Add("L1-WORLD-01", ValidationSeverity.Error, "manifest", "", new Vec2Dto(), "Manifest or world coordinates missing.");
                return;
            }

            ValidateWorld(manifest.world, report);
            ValidateDistricts(manifest, report);
            var profileMap = ValidateRoadProfiles(manifest, report);
            ValidateLandmarks(manifest, report);
            ValidateWaterPlacement(manifest, chunks, report);
            ValidateChunksAndOwnership(manifest, chunks, report);
            ValidateParkingAreas(manifest, chunks, report);

            // Check road segment speed & profile references
            if (manifest.roadSegments != null)
            {
                for (int i = 0; i < manifest.roadSegments.Length; i++)
                {
                    RoadSegmentDto rs = manifest.roadSegments[i];
                    if (string.IsNullOrEmpty(rs.profileId) || !profileMap.TryGetValue(rs.profileId, out RoadProfileDto prof))
                    {
                        report.Add("L1-ROAD-01", ValidationSeverity.Error, rs.id, "", new Vec2Dto(), $"Unknown road profile '{rs.profileId}'.");
                    }
                    else if (Math.Abs(rs.derivedRowWidthM - prof.declaredRowWidthM) > 0.01f)
                    {
                        report.Add("L1-ROAD-01", ValidationSeverity.Error, rs.id, "", new Vec2Dto(),
                            $"derivedRowWidthM ({rs.derivedRowWidthM:F2}) != profile ROW ({prof.declaredRowWidthM:F2}).");
                    }
                    if (rs.speedLimitKmh <= 0)
                    {
                        report.Add("L1-ROAD-02", ValidationSeverity.Error, rs.id, "", new Vec2Dto(), $"Invalid speedLimitKmh={rs.speedLimitKmh}.");
                    }
                }
            }
        }

        private static void ValidateWorld(WorldCoordinatesDto w, ValidationReport report)
        {
            float pw = w.playableMaxXZ.x - w.playableMinXZ.x;
            float pd = w.playableMaxXZ.y - w.playableMinXZ.y;
            float gridSpan = w.chunkSizeMeters * w.chunkGridCount;
            bool ok = CityGeometryMath.IsFinite(pw) && CityGeometryMath.IsFinite(pd)
                && pw > 0f && pd > 0f && w.chunkSizeMeters > 0f && w.chunkGridCount > 0
                && gridSpan >= pw && gridSpan >= pd
                && Math.Abs(w.seaLevelY) < 1e-4f
                && w.coastalElevationY >= w.seaLevelY + 1.0f;
            if (!ok)
            {
                report.Add("L1-WORLD-01", ValidationSeverity.Error, "world", "", new Vec2Dto(),
                    $"Invalid world dims: playable={pw:F1}x{pd:F1}, gridSpan={gridSpan:F1}, seaY={w.seaLevelY:F2}, coastalY={w.coastalElevationY:F2}.");
            }
        }

        private static void ValidateDistricts(CityManifestDto manifest, ValidationReport report)
        {
            DistrictDto[] ds = manifest.districts ?? Array.Empty<DistrictDto>();
            double totalArea = 0.0;
            for (int i = 0; i < ds.Length; i++)
            {
                DistrictDto a = ds[i];
                float area = CityGeometryMath.PolygonArea(a.boundsPolygonXZ);
                if (area <= 0f)
                {
                    report.Add("L1-DIST-01", ValidationSeverity.Error, a.id, "", new Vec2Dto(), "District polygon has zero or invalid area.");
                    continue;
                }
                totalArea += area;
                for (int j = i + 1; j < ds.Length; j++)
                {
                    DistrictDto b = ds[j];
                    if (CityGeometryMath.PolygonsProperlyOverlap(a.boundsPolygonXZ, b.boundsPolygonXZ, 0.05f))
                    {
                        report.Add("L1-DIST-01", ValidationSeverity.Error, $"{a.id}<->{b.id}", "",
                            CityGeometryMath.PolygonCentroid(a.boundsPolygonXZ),
                            $"Districts '{a.id}' and '{b.id}' overlap.");
                    }
                }
            }

            double expected = (double)(manifest.world.playableMaxXZ.x - manifest.world.playableMinXZ.x)
                            * (manifest.world.playableMaxXZ.y - manifest.world.playableMinXZ.y);
            if (ds.Length > 0 && Math.Abs(totalArea - expected) > 1.0)
            {
                report.Add("L1-DIST-01", ValidationSeverity.Error, "districts_total", "", new Vec2Dto(),
                    $"District area sum {totalArea:F1} m² != expected {expected:F1} m².");
            }
        }

        private static Dictionary<string, RoadProfileDto> ValidateRoadProfiles(CityManifestDto manifest, ValidationReport report)
        {
            var map = new Dictionary<string, RoadProfileDto>(StringComparer.Ordinal);
            RoadProfileDto[] profiles = manifest.roadProfiles ?? Array.Empty<RoadProfileDto>();
            for (int i = 0; i < profiles.Length; i++)
            {
                RoadProfileDto p = profiles[i];
                map[p.profileId] = p;
                float computed = p.ComputeRowWidth();
                if (Math.Abs(computed - p.declaredRowWidthM) > 0.001f)
                {
                    report.Add("L1-ROAD-01", ValidationSeverity.Error, p.profileId, "", new Vec2Dto(),
                        $"ROW sum mismatch: computed {computed:F3} m != declared {p.declaredRowWidthM:F3} m.");
                }
                int totalLanes = p.lanesForward + p.lanesBackward;
                if (totalLanes > 0 && (p.laneWidthM < 2.75f || p.laneWidthM > 4.25f) && p.roadClass != (int)RoadClass.Cycle)
                {
                    report.Add("L1-ROAD-02", ValidationSeverity.Error, p.profileId, "", new Vec2Dto(),
                        $"Vehicle laneWidthM ({p.laneWidthM:F2}) out of [2.75, 4.25].");
                }
                if (p.speedLimitKmh <= 0)
                {
                    report.Add("L1-ROAD-02", ValidationSeverity.Error, p.profileId, "", new Vec2Dto(),
                        $"Profile speedLimitKmh must be > 0 (got {p.speedLimitKmh}).");
                }
            }
            return map;
        }

        private static void ValidateLandmarks(CityManifestDto manifest, ValidationReport report)
        {
            var distMap = new Dictionary<string, DistrictDto>(StringComparer.Ordinal);
            if (manifest.districts != null)
                foreach (var d in manifest.districts) distMap[d.id] = d;

            var fpMap = new Dictionary<string, BuildingFootprintDto>(StringComparer.Ordinal);
            if (manifest.landmarkFootprints != null)
                foreach (var fp in manifest.landmarkFootprints) fpMap[fp.id] = fp;

            if (manifest.landmarks == null) return;
            for (int i = 0; i < manifest.landmarks.Length; i++)
            {
                LandmarkDto lm = manifest.landmarks[i];
                if (!distMap.TryGetValue(lm.districtId, out DistrictDto dist))
                {
                    report.Add("L1-LM-01", ValidationSeverity.Error, lm.id, lm.primaryChunkKey, lm.footprintCentroidXZ,
                        $"Unknown districtId '{lm.districtId}'.");
                    continue;
                }
                if (!CityGeometryMath.PointInOrOnPolygon(lm.footprintCentroidXZ.x, lm.footprintCentroidXZ.y, dist.boundsPolygonXZ, 0.05f))
                {
                    report.Add("L1-LM-01", ValidationSeverity.Error, lm.id, lm.primaryChunkKey, lm.footprintCentroidXZ,
                        $"Landmark centroid falls outside district '{lm.districtId}'.");
                }
                if (string.IsNullOrEmpty(lm.footprintId) || !fpMap.TryGetValue(lm.footprintId, out BuildingFootprintDto fp))
                {
                    report.Add("L1-LM-01", ValidationSeverity.Error, lm.id, lm.primaryChunkKey, lm.footprintCentroidXZ,
                        $"Missing landmark footprint '{lm.footprintId}'.");
                    continue;
                }
                Vec2Dto computedCentroid = CityGeometryMath.PolygonCentroid(fp.polygonXZ);
                float offset = CityGeometryMath.Distance2D(computedCentroid, lm.footprintCentroidXZ);
                if (offset > 0.5f)
                {
                    report.Add("L1-LM-01", ValidationSeverity.Warning, lm.id, lm.primaryChunkKey, lm.footprintCentroidXZ,
                        $"Landmark centroid differs from footprint polygon centroid by {offset:F2} m (> 0.5 m).",
                        "Align footprintCentroidXZ to exact geometric polygon centroid and place pivot via assetPivotOffsetXYZ.");
                }
            }
        }

        private static void ValidateWaterPlacement(CityManifestDto manifest, CityChunkDto[] chunks, ValidationReport report)
        {
            WaterBodyDto[] waters = manifest.waterBodies ?? Array.Empty<WaterBodyDto>();
            if (waters.Length == 0) return;

            // Landmarks vs Water
            var lmFp = new Dictionary<string, BuildingFootprintDto>(StringComparer.Ordinal);
            if (manifest.landmarkFootprints != null)
                foreach (var fp in manifest.landmarkFootprints) lmFp[fp.id] = fp;

            if (manifest.landmarks != null)
            {
                foreach (var lm in manifest.landmarks)
                {
                    if (lm.isMarineStructure || !lmFp.TryGetValue(lm.footprintId, out var fp)) continue;
                    foreach (var wb in waters)
                    {
                        if (CityGeometryMath.PolygonsProperlyOverlap(fp.polygonXZ, wb.polygonXZ, 0.05f))
                        {
                            report.Add("L1-WATER-01", ValidationSeverity.Error, lm.id, lm.primaryChunkKey, lm.footprintCentroidXZ,
                                $"Non-marine landmark '{lm.id}' overlaps water body '{wb.id}'.");
                        }
                    }
                }
            }

            // Buildings vs Water
            if (chunks == null) return;
            foreach (var chk in chunks)
            {
                var fpMap = new Dictionary<string, BuildingFootprintDto>(StringComparer.Ordinal);
                if (chk.buildingFootprints != null)
                    foreach (var fp in chk.buildingFootprints) fpMap[fp.id] = fp;

                if (chk.buildings == null) continue;
                foreach (var b in chk.buildings)
                {
                    if (b.isMarineStructure || !fpMap.TryGetValue(b.footprintId, out var fp)) continue;
                    foreach (var wb in waters)
                    {
                        if (wb.kind == (int)WaterBodyKind.Fountain) continue;
                        if (CityGeometryMath.PolygonsProperlyOverlap(fp.polygonXZ, wb.polygonXZ, 0.05f))
                        {
                            report.Add("L1-WATER-01", ValidationSeverity.Error, b.id, chk.chunkKey, fp.centroidXZ,
                                $"Non-marine building '{b.id}' overlaps water body '{wb.id}'.");
                        }
                    }
                }
            }
        }

        private static void ValidateChunksAndOwnership(CityManifestDto manifest, CityChunkDto[] chunks, ValidationReport report)
        {
            var seenBuildings = new HashSet<string>(StringComparer.Ordinal);
            var seenLandmarks = new HashSet<string>(StringComparer.Ordinal);

            if (manifest.landmarks != null)
            {
                foreach (var lm in manifest.landmarks)
                {
                    if (string.IsNullOrEmpty(lm.primaryChunkKey))
                    {
                        report.Add("L1-CHK-01", ValidationSeverity.Error, lm.id, "", lm.footprintCentroidXZ, "Landmark missing primaryChunkKey.");
                    }
                    else if (!seenLandmarks.Add(lm.id))
                    {
                        report.Add("L1-CHK-01", ValidationSeverity.Error, lm.id, lm.primaryChunkKey, lm.footprintCentroidXZ, "Duplicate landmark ID.");
                    }
                    ChunkCoordDto cc = manifest.world.WorldToChunk(lm.footprintCentroidXZ.x, lm.footprintCentroidXZ.y);
                    if (cc.cx < 0 || cc.cx >= manifest.world.chunkGridCount || cc.cz < 0 || cc.cz >= manifest.world.chunkGridCount)
                    {
                        report.Add("L1-CHK-01", ValidationSeverity.Error, lm.id, cc.ToKey(), lm.footprintCentroidXZ, "Landmark chunk coord out of grid range.");
                    }
                }
            }

            if (chunks == null) return;
            foreach (var chk in chunks)
            {
                if (chk.schemaVersion != manifest.schemaVersion)
                {
                    report.Add("L1-CHK-01", ValidationSeverity.Error, chk.chunkKey, chk.chunkKey, new Vec2Dto(),
                        $"Chunk schemaVersion '{chk.schemaVersion}' != manifest '{manifest.schemaVersion}'.");
                }
                if (chk.cx < 0 || chk.cx >= manifest.world.chunkGridCount || chk.cz < 0 || chk.cz >= manifest.world.chunkGridCount)
                {
                    report.Add("L1-CHK-01", ValidationSeverity.Error, chk.chunkKey, chk.chunkKey, new Vec2Dto(),
                        $"Chunk coord ({chk.cx},{chk.cz}) out of [0,{manifest.world.chunkGridCount - 1}].");
                }
                if (chk.buildings == null) continue;
                foreach (var b in chk.buildings)
                {
                    if (string.IsNullOrEmpty(b.primaryChunkKey) || b.primaryChunkKey != chk.chunkKey)
                    {
                        report.Add("L1-CHK-01", ValidationSeverity.Error, b.id, chk.chunkKey, new Vec2Dto(),
                            $"Building primaryChunkKey '{b.primaryChunkKey}' != owning chunk '{chk.chunkKey}'.");
                    }
                    if (!seenBuildings.Add(b.id))
                    {
                        report.Add("L1-CHK-01", ValidationSeverity.Error, b.id, chk.chunkKey, new Vec2Dto(),
                            $"Building '{b.id}' duplicated across chunks.");
                    }
                }
            }
        }

        private static void ValidateParkingAreas(CityManifestDto manifest, CityChunkDto[] chunks, ValidationReport report)
        {
            if (chunks == null) return;
            var roadIds = new HashSet<string>(StringComparer.Ordinal);
            if (manifest.roadSegments != null)
                foreach (var r in manifest.roadSegments) roadIds.Add(r.id);

            foreach (var chk in chunks)
            {
                if (chk.parkingAreas == null) continue;
                foreach (var pk in chk.parkingAreas)
                {
                    if (string.IsNullOrEmpty(pk.accessRoadId) || !roadIds.Contains(pk.accessRoadId))
                    {
                        report.Add("L1-PARK-01", ValidationSeverity.Error, pk.id, chk.chunkKey,
                            CityGeometryMath.PolygonCentroid(pk.polygonXZ),
                            $"ParkingArea missing valid accessRoadId '{pk.accessRoadId}'.");
                    }
                    if (pk.stallCount < 1 || pk.stallWidthM < 2.2f || pk.stallLengthM < 4.8f)
                    {
                        report.Add("L1-PARK-01", ValidationSeverity.Error, pk.id, chk.chunkKey,
                            CityGeometryMath.PolygonCentroid(pk.polygonXZ),
                            $"Invalid parking stall spec: count={pk.stallCount}, size={pk.stallWidthM}x{pk.stallLengthM}m.");
                    }
                }
            }
        }
    }
}
