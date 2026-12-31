using System;
using System.Collections.Generic;
using Novara.CityData;

namespace Novara.CityValidator
{
    public static class CityGeometryLevel2Validator
    {
        public static void Run(
            CityManifestDto manifest,
            CityChunkDto[] chunks,
            PedestrianPathsDto pedPaths,
            ValidationReport report)
        {
            if (manifest == null) return;
            ValidatePolygons(manifest, chunks, report);
            ValidateRoadNetworkAndIntersections(manifest, report);
            ValidateBuildingsAndCollisions(manifest, chunks, report);
            ValidateWalkwaysAndParkingClearance(manifest, chunks, pedPaths, report);
            ValidateChunkSeams(manifest, chunks, report);
        }

        private static void ValidatePolygons(CityManifestDto manifest, CityChunkDto[] chunks, ValidationReport report)
        {
            void CheckPoly(string id, string chk, Vec2Dto[] poly)
            {
                if (poly == null || poly.Length < 3)
                {
                    report.Add("L2-POLY-01", ValidationSeverity.Error, id, chk, new Vec2Dto(), "Polygon has fewer than 3 vertices.");
                    return;
                }
                for (int i = 0; i < poly.Length; i++)
                {
                    if (!CityGeometryMath.IsFinite(poly[i]))
                    {
                        report.Add("L2-POLY-01", ValidationSeverity.Error, id, chk, new Vec2Dto(), "Polygon contains NaN/Infinity vertex.");
                        return;
                    }
                }
                if (CityGeometryMath.PolygonSelfIntersects(poly))
                {
                    report.Add("L2-POLY-01", ValidationSeverity.Error, id, chk, poly[0], "Polygon is self-intersecting (bowtie).");
                }
                if (!CityGeometryMath.IsCCW(poly))
                {
                    report.Add("L2-POLY-01", ValidationSeverity.Error, id, chk, poly[0], "Polygon winding must be CCW.");
                }
            }

            if (manifest.districts != null)
                foreach (var d in manifest.districts) CheckPoly(d.id, "manifest", d.boundsPolygonXZ);
            if (manifest.waterBodies != null)
                foreach (var wb in manifest.waterBodies) CheckPoly(wb.id, "manifest", wb.polygonXZ);
            if (manifest.landmarkFootprints != null)
                foreach (var fp in manifest.landmarkFootprints) CheckPoly(fp.id, "manifest", fp.polygonXZ);
            if (chunks == null) return;
            foreach (var chk in chunks)
            {
                if (chk.parcels != null)
                    foreach (var p in chk.parcels) CheckPoly(p.id, chk.chunkKey, p.polygonXZ);
                if (chk.buildingFootprints != null)
                    foreach (var fp in chk.buildingFootprints) CheckPoly(fp.id, chk.chunkKey, fp.polygonXZ);
                if (chk.publicSpaces != null)
                    foreach (var ps in chk.publicSpaces) CheckPoly(ps.id, chk.chunkKey, ps.polygonXZ);
                if (chk.parkingAreas != null)
                    foreach (var pk in chk.parkingAreas) CheckPoly(pk.id, chk.chunkKey, pk.polygonXZ);
            }
        }

        private static void ValidateRoadNetworkAndIntersections(CityManifestDto manifest, ValidationReport report)
        {
            RoadSegmentDto[] roads = manifest.roadSegments ?? Array.Empty<RoadSegmentDto>();
            IntersectionDto[] ints = manifest.intersections ?? Array.Empty<IntersectionDto>();
            var intMap = new Dictionary<string, IntersectionDto>(StringComparer.Ordinal);
            var adj = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (var inter in ints)
            {
                intMap[inter.id] = inter;
                adj[inter.id] = new List<string>();
            }

            // INT spacing
            for (int i = 0; i < ints.Length; i++)
            {
                for (int j = i + 1; j < ints.Length; j++)
                {
                    float dist = CityGeometryMath.DistanceXZ(ints[i].centerXYZ, ints[j].centerXYZ);
                    float minDist = ints[i].outerRadiusM + ints[j].outerRadiusM + 4.0f;
                    if (dist < minDist)
                    {
                        report.Add("L2-INT-01", ValidationSeverity.Error, $"{ints[i].id}<->{ints[j].id}", "manifest",
                            new Vec2Dto(ints[i].centerXYZ.x, ints[i].centerXYZ.z),
                            $"Intersections too close: {dist:F2} m < {minDist:F2} m.");
                    }
                }
            }

            // Roundabouts
            if (manifest.roundabouts != null)
            {
                foreach (var rb in manifest.roundabouts)
                {
                    float ring = rb.outerRadiusM - rb.innerIslandRadiusM;
                    if (rb.outerRadiusM < 12f || rb.innerIslandRadiusM < 4f || ring < 7f)
                    {
                        report.Add("L2-INT-01", ValidationSeverity.Error, rb.id, "manifest",
                            new Vec2Dto(rb.centerXYZ.x, rb.centerXYZ.z),
                            $"Invalid roundabout dims: outer={rb.outerRadiusM:F1}, inner={rb.innerIslandRadiusM:F1}, ring={ring:F1}.");
                    }
                }
            }

            // Road endpoint gap check + graph adjacency + coastline check
            var vehicleNodes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rs in roads)
            {
                if (rs.controlPoints == null || rs.controlPoints.Length < 2)
                {
                    report.Add("L2-ROAD-01", ValidationSeverity.Error, rs.id, "manifest", new Vec2Dto(), "RoadSegment needs >= 2 control points.");
                    continue;
                }
                if (!intMap.TryGetValue(rs.fromIntersectionId, out var a) || !intMap.TryGetValue(rs.toIntersectionId, out var b))
                {
                    report.Add("L2-ROAD-01", ValidationSeverity.Error, rs.id, "manifest",
                        new Vec2Dto(rs.controlPoints[0].x, rs.controlPoints[0].z),
                        $"Road endpoint intersection missing ({rs.fromIntersectionId} -> {rs.toIntersectionId}).");
                    continue;
                }
                float gapA = CityGeometryMath.DistanceXZ(rs.controlPoints[0], a.centerXYZ);
                float gapB = CityGeometryMath.DistanceXZ(rs.controlPoints[rs.controlPoints.Length - 1], b.centerXYZ);
                if (gapA > a.outerRadiusM + 0.05f || gapB > b.outerRadiusM + 0.05f)
                {
                    report.Add("L2-ROAD-01", ValidationSeverity.Error, rs.id, "manifest",
                        new Vec2Dto(rs.controlPoints[0].x, rs.controlPoints[0].z),
                        $"Road gap detected: startGap={gapA:F2}m (max {a.outerRadiusM:F2}), endGap={gapB:F2}m (max {b.outerRadiusM:F2}).");
                }

                // Check road points do not enter sea/water unless planned marine pier
                if (!rs.isPlannedMarinePier && manifest.waterBodies != null)
                {
                    foreach (var pt in rs.controlPoints)
                    {
                        foreach (var wb in manifest.waterBodies)
                        {
                            if (wb.kind == (int)WaterBodyKind.Fountain) continue;
                            if (CityGeometryMath.PointInPolygon(pt.x, pt.z, wb.polygonXZ))
                            {
                                report.Add("L2-ROAD-03", ValidationSeverity.Error, rs.id, "manifest", new Vec2Dto(pt.x, pt.z),
                                    $"Road control point ({pt.x:F1},{pt.z:F1}) falls inside water body '{wb.id}'.");
                            }
                        }
                    }
                }

                if (rs.roadClass != (int)RoadClass.Pedestrian && rs.roadClass != (int)RoadClass.Cycle)
                {
                    adj[a.id].Add(b.id);
                    adj[b.id].Add(a.id);
                    vehicleNodes.Add(a.id);
                    vehicleNodes.Add(b.id);
                }
            }

            // BFS connectivity of vehicle graph (L2-ROAD-02)
            if (vehicleNodes.Count > 0)
            {
                var visited = new HashSet<string>(StringComparer.Ordinal);
                var q = new Queue<string>();
                string start = "";
                foreach (var n in vehicleNodes) { start = n; break; }
                q.Enqueue(start);
                visited.Add(start);
                while (q.Count > 0)
                {
                    string cur = q.Dequeue();
                    foreach (var nxt in adj[cur])
                        if (visited.Add(nxt)) q.Enqueue(nxt);
                }
                if (visited.Count < vehicleNodes.Count)
                {
                    report.Add("L2-ROAD-02", ValidationSeverity.Error, "vehicle_graph", "manifest", new Vec2Dto(),
                        $"Disconnected vehicle road graph: {visited.Count}/{vehicleNodes.Count} nodes reachable.");
                }
            }
        }

        private static void ValidateBuildingsAndCollisions(CityManifestDto manifest, CityChunkDto[] chunks, ValidationReport report)
        {
            if (chunks == null) return;
            var profMap = new Dictionary<string, RoadProfileDto>(StringComparer.Ordinal);
            if (manifest.roadProfiles != null)
                foreach (var p in manifest.roadProfiles) profMap[p.profileId] = p;

            foreach (var chk in chunks)
            {
                var parcelMap = new Dictionary<string, ParcelDto>(StringComparer.Ordinal);
                if (chk.parcels != null)
                    foreach (var p in chk.parcels) parcelMap[p.id] = p;

                var fpMap = new Dictionary<string, BuildingFootprintDto>(StringComparer.Ordinal);
                if (chk.buildingFootprints != null)
                    foreach (var fp in chk.buildingFootprints) fpMap[fp.id] = fp;

                BuildingDto[] bldgs = chk.buildings ?? Array.Empty<BuildingDto>();
                for (int i = 0; i < bldgs.Length; i++)
                {
                    BuildingDto b = bldgs[i];
                    if (!fpMap.TryGetValue(b.footprintId, out var fp))
                    {
                        report.Add("L2-BLDG-01", ValidationSeverity.Error, b.id, chk.chunkKey, new Vec2Dto(), "Missing building footprint.");
                        continue;
                    }

                    // Concave OBB check (L2-COLL-01)
                    if ((fp.isConcave || fp.obbToAreaRatio > 1.25f) && b.collisionMode == (int)CollisionMode.SingleBox)
                    {
                        report.Add("L2-COLL-01", ValidationSeverity.Error, b.id, chk.chunkKey, fp.centroidXZ,
                            $"Concave building (OBB/area={fp.obbToAreaRatio:F2}) must not use SingleBox collisionMode.");
                    }

                    // Collider bounds must not protrude > 0.10m beyond footprint bounding rect
                    if (b.collisionBounds != null)
                    {
                        foreach (var cb in b.collisionBounds)
                        {
                            if (cb.minX < fp.boundingRectXZ.minX - 0.10f || cb.maxX > fp.boundingRectXZ.maxX + 0.10f
                                || cb.minZ < fp.boundingRectXZ.minZ - 0.10f || cb.maxZ > fp.boundingRectXZ.maxZ + 0.10f)
                            {
                                report.Add("L2-COLL-01", ValidationSeverity.Error, b.id, chk.chunkKey, fp.centroidXZ,
                                    "Collision bound protrudes > 0.10m outside building footprint.");
                            }
                        }
                    }

                    // Building vs Parcel containment
                    if (parcelMap.TryGetValue(b.parcelId, out var parcel))
                    {
                        foreach (var v in fp.polygonXZ)
                        {
                            if (!CityGeometryMath.PointInOrOnPolygon(v.x, v.y, parcel.polygonXZ, 0.10f))
                            {
                                report.Add("L2-BLDG-01", ValidationSeverity.Error, b.id, chk.chunkKey, v,
                                    $"Building vertex ({v.x:F1},{v.y:F1}) outside parcel '{parcel.id}'.");
                                break;
                            }
                        }
                    }

                    // Building vs Road corridor clearance (>= 0.25m)
                    if (manifest.roadSegments != null)
                    {
                        foreach (var rs in manifest.roadSegments)
                        {
                            if (rs.controlPoints == null || rs.controlPoints.Length < 2) continue;
                            float halfRow = rs.derivedRowWidthM * 0.5f;
                            for (int s = 0; s < rs.controlPoints.Length - 1; s++)
                            {
                                Vec2Dto p0 = new Vec2Dto(rs.controlPoints[s].x, rs.controlPoints[s].z);
                                Vec2Dto p1 = new Vec2Dto(rs.controlPoints[s + 1].x, rs.controlPoints[s + 1].z);
                                // Axis-aligned corridor rect check for straight segments + sample points
                                RectXZDto segRect = new RectXZDto(
                                    Math.Min(p0.x, p1.x) - halfRow,
                                    Math.Min(p0.y, p1.y) - halfRow,
                                    Math.Max(p0.x, p1.x) + halfRow,
                                    Math.Max(p0.y, p1.y) + halfRow);
                                if (Math.Abs(p0.x - p1.x) < 0.01f || Math.Abs(p0.y - p1.y) < 0.01f)
                                {
                                    // Subtract road ROW margin (only flag if overlapping inside ROW + 0.25m)
                                    if (CityGeometryMath.RectsOverlap(fp.boundingRectXZ, segRect, -0.25f))
                                    {
                                        report.Add("L2-BLDG-01", ValidationSeverity.Error, b.id, chk.chunkKey, fp.centroidXZ,
                                            $"Building overlaps road corridor '{rs.id}' (ROW={rs.derivedRowWidthM:F1}m).");
                                    }
                                }
                            }
                        }
                    }

                    // Building vs Building overlap inside chunk
                    for (int j = i + 1; j < bldgs.Length; j++)
                    {
                        if (!fpMap.TryGetValue(bldgs[j].footprintId, out var fp2)) continue;
                        if (fp.isPartyWall && fp2.isPartyWall) continue;
                        if (CityGeometryMath.PolygonsProperlyOverlap(fp.polygonXZ, fp2.polygonXZ, 0.05f))
                        {
                            report.Add("L2-BLDG-01", ValidationSeverity.Error, $"{b.id}<->{bldgs[j].id}", chk.chunkKey, fp.centroidXZ,
                                "Buildings overlap.");
                        }
                    }
                }
            }
        }

        private static void ValidateWalkwaysAndParkingClearance(
            CityManifestDto manifest,
            CityChunkDto[] chunks,
            PedestrianPathsDto pedPaths,
            ValidationReport report)
        {
            if (pedPaths != null && pedPaths.edges != null)
            {
                foreach (var e in pedPaths.edges)
                {
                    if (e.widthM < 2.20f)
                    {
                        report.Add("L2-SW-01", ValidationSeverity.Error, e.id, "", new Vec2Dto(),
                            $"Pedestrian edge width {e.widthM:F2} m < 2.20 m minimum.");
                    }
                }
            }

            if (chunks == null || manifest.roadSegments == null) return;
            var profMap = new Dictionary<string, RoadProfileDto>(StringComparer.Ordinal);
            if (manifest.roadProfiles != null)
                foreach (var p in manifest.roadProfiles) profMap[p.profileId] = p;

            // Ensure LayBy parking areas & Spawn_HeroVehicle anchors do NOT sit inside moving traffic lanes!
            foreach (var chk in chunks)
            {
                if (chk.publicSpaces != null)
                {
                    foreach (var ps in chk.publicSpaces)
                    {
                        if (ps.minWalkwayClearanceM < 2.20f)
                        {
                            report.Add("L2-SW-01", ValidationSeverity.Error, ps.id, chk.chunkKey,
                                CityGeometryMath.PolygonCentroid(ps.polygonXZ),
                                $"PublicSpace walkway clearance {ps.minWalkwayClearanceM:F2} m < 2.20 m.");
                        }
                        if (ps.anchorPoints != null)
                        {
                            foreach (var ap in ps.anchorPoints)
                            {
                                if (ap.tag == "Spawn_HeroVehicle")
                                {
                                    CheckNotOnMovingLane(ap.posXYZ, ap.tag, chk.chunkKey, manifest, profMap, report);
                                }
                            }
                        }
                    }
                }

                if (chk.parkingAreas != null)
                {
                    foreach (var pk in chk.parkingAreas)
                    {
                        if (pk.kind != (int)ParkingKind.LayBy) continue;
                        Vec2Dto c = CityGeometryMath.PolygonCentroid(pk.polygonXZ);
                        CheckNotOnMovingLane(new Vec3Dto(c.x, 2.5f, c.y), pk.id, chk.chunkKey, manifest, profMap, report);
                    }
                }
            }
        }

        private static void CheckNotOnMovingLane(
            Vec3Dto pt,
            string id,
            string chkKey,
            CityManifestDto manifest,
            Dictionary<string, RoadProfileDto> profMap,
            ValidationReport report)
        {
            foreach (var rs in manifest.roadSegments)
            {
                if (rs.roadClass == (int)RoadClass.Pedestrian || rs.roadClass == (int)RoadClass.Cycle) continue;
                if (!profMap.TryGetValue(rs.profileId, out var prof)) continue;
                float halfCarriage = prof.ComputeCarriagewayWidth() * 0.5f;
                for (int s = 0; s < rs.controlPoints.Length - 1; s++)
                {
                    Vec2Dto a = new Vec2Dto(rs.controlPoints[s].x, rs.controlPoints[s].z);
                    Vec2Dto b = new Vec2Dto(rs.controlPoints[s + 1].x, rs.controlPoints[s + 1].z);
                    float d = CityGeometryMath.PointToSegmentDistance(new Vec2Dto(pt.x, pt.z), a, b);
                    if (d < halfCarriage)
                    {
                        report.Add("L2-SW-01", ValidationSeverity.Error, id, chkKey, new Vec2Dto(pt.x, pt.z),
                            $"Vehicle spawn/lay-by '{id}' at ({pt.x:F2},{pt.z:F2}) lies INSIDE moving carriageway of '{rs.id}' (dist={d:F2}m < half={halfCarriage:F2}m).");
                    }
                }
            }
        }

        private static void ValidateChunkSeams(CityManifestDto manifest, CityChunkDto[] chunks, ValidationReport report)
        {
            if (manifest.roadSegments == null || chunks == null) return;
            var chunkByKey = new Dictionary<string, CityChunkDto>(StringComparer.Ordinal);
            foreach (var c in chunks) chunkByKey[c.chunkKey] = c;

            foreach (var rs in manifest.roadSegments)
            {
                if (rs.chunkKeys == null || rs.chunkKeys.Length < 2) continue;
                for (int i = 0; i < rs.chunkKeys.Length; i++)
                {
                    string key = rs.chunkKeys[i].ToKey();
                    if (!chunkByKey.TryGetValue(key, out var chk)) continue;
                    bool found = false;
                    if (chk.clippedRoadSlices != null)
                        foreach (var sl in chk.clippedRoadSlices)
                            if (sl.roadSegmentId == rs.id) { found = true; break; }
                    if (!found)
                    {
                        report.Add("L2-CHK-02", ValidationSeverity.Error, rs.id, key, new Vec2Dto(),
                            $"Road '{rs.id}' spans chunk '{key}' but clippedRoadSlices entry is missing.");
                    }
                }
            }
        }
    }
}
