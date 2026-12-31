using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Novara.CityCore.Generation;
using Novara.CityData;
using Novara.CityValidator;

namespace Novara.SimTests
{
    internal static class CityCoreTests
    {
        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            IncludeFields = true,
            WriteIndented = false
        };

        private static string FindDataDir()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "Assets", "_Project", "Data", "NovaraCity");
                if (File.Exists(Path.Combine(candidate, "city_manifest.json")))
                    return candidate;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("Could not locate Assets/_Project/Data/NovaraCity/city_manifest.json");
        }

        private static T Clone<T>(T obj)
        {
            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(obj, JsonOpts), JsonOpts);
        }

        private static string ComputeSha256Hex(string text)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public static void Run(Action<bool, string> assert)
        {
            Console.WriteLine("--- Novara.CityCore Data & Validator Tests ---");
            string dataDir = FindDataDir();

            string manifestRaw = File.ReadAllText(Path.Combine(dataDir, "city_manifest.json"), Encoding.UTF8);
            var manifest = JsonSerializer.Deserialize<CityManifestDto>(manifestRaw, JsonOpts);
            assert(manifest != null, "city_manifest.json deserializes via System.Text.Json (IncludeFields=true)");
            assert(manifest.districts.Length == 13, $"13 non-overlapping world zones loaded (got {manifest.districts.Length})");
            assert(manifest.roadProfiles.Length == 12, $"12 canonical road profiles loaded (got {manifest.roadProfiles.Length})");
            assert(manifest.landmarks.Length == 9, $"9 canonical landmarks loaded (got {manifest.landmarks.Length})");
            assert(manifest.chunkIndex.Length == 9, $"9 Vertical Slice chunks indexed (got {manifest.chunkIndex.Length})");

            var chunks = new CityChunkDto[manifest.chunkIndex.Length];
            bool hashesMatch = true;
            int totalBuildings = 0;
            BuildingDto cmCafe = null;
            BuildingFootprintDto cmCafeFp = null;
            ParkingAreaDto heroLayBy = null;
            AnchorPointDto heroSpawn = null;

            for (int i = 0; i < manifest.chunkIndex.Length; i++)
            {
                var entry = manifest.chunkIndex[i];
                string full = Path.Combine(dataDir, entry.filePath.Replace('/', Path.DirectorySeparatorChar));
                string raw = File.ReadAllText(full, Encoding.UTF8);
                if (!string.Equals(ComputeSha256Hex(raw), entry.dataHashSha256, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"    SHA mismatch on {entry.chunkKey}");
                    hashesMatch = false;
                }
                chunks[i] = JsonSerializer.Deserialize<CityChunkDto>(raw, JsonOpts);
                totalBuildings += chunks[i].buildings.Length;
                foreach (var b in chunks[i].buildings)
                    if (b.id == "CM-Cafe") cmCafe = b;
                foreach (var fp in chunks[i].buildingFootprints)
                    if (fp.id == "fp_CM-Cafe") cmCafeFp = fp;
                foreach (var pk in chunks[i].parkingAreas)
                    if (pk.id == "pk_hero_layby") heroLayBy = pk;
                foreach (var ps in chunks[i].publicSpaces)
                    foreach (var ap in ps.anchorPoints)
                        if (ap.tag == "Spawn_HeroVehicle") heroSpawn = ap;
            }

            assert(hashesMatch, "All 9 chunk JSON SHA-256 hashes match manifest chunkIndex");
            assert(totalBuildings == 28, $"28 non-landmark slice buildings loaded (got {totalBuildings})");

            var pedPaths = JsonSerializer.Deserialize<PedestrianPathsDto>(
                File.ReadAllText(Path.Combine(dataDir, "nav", "pedestrian_paths.json"), Encoding.UTF8), JsonOpts);
            var trafficRoutes = JsonSerializer.Deserialize<TrafficRoutesDto>(
                File.ReadAllText(Path.Combine(dataDir, "nav", "traffic_routes.json"), Encoding.UTF8), JsonOpts);

            // Positive: Full validator run on canonical data
            ValidationReport clean = CityValidatorRunner.ValidateAll(manifest, chunks, pedPaths);
            if (!clean.Passed || clean.WarningCount > 0)
            {
                foreach (var issue in clean.Issues) Console.WriteLine("    " + issue);
            }
            assert(clean.ErrorCount == 0, $"Canonical CityData passes L1+L2 with 0 ERRORs (got {clean.ErrorCount})");
            assert(clean.WarningCount == 0, $"Canonical CityData passes L1+L2 with 0 WARNINGs (got {clean.WarningCount})");

            // Positive: All 12 road profile ROW sums
            bool allRowsExact = true;
            foreach (var p in manifest.roadProfiles)
                if (Math.Abs(p.ComputeRowWidth() - p.declaredRowWidthM) > 0.001f) allRowsExact = false;
            assert(allRowsExact, "All 12 road profiles satisfy exact ROW sum with zero double-counting");

            // Positive: Novara Spire pivot calculation (centered + rotated offset)
            var spire = manifest.landmarks[0];
            var centeredPivot = WorldCoordinatesDto.ComputePlacementPivot(spire.footprintCentroidXZ, spire.groundY, new Vec3Dto(0f, 0f, 0f), 1f, 0f);
            assert(Math.Abs(centeredPivot.x - 69f) < 0.01f && Math.Abs(centeredPivot.y - 2.5f) < 0.01f && Math.Abs(centeredPivot.z - 298f) < 0.01f,
                "Novara Spire centered placement pivot == (69, 2.5, 298)");
            var rotPivot = WorldCoordinatesDto.ComputePlacementPivot(spire.footprintCentroidXZ, spire.groundY, new Vec3Dto(2f, 0f, 5f), 1f, 90f);
            assert(Math.Abs(rotPivot.x - 64f) < 0.01f && Math.Abs(rotPivot.z - 300f) < 0.01f,
                "ComputePlacementPivot rotates local offset 90 deg CW around +Y -> (64, 2.5, 300)");

            // Positive: WorldToChunk boundaries
            var w = manifest.world;
            assert(w.WorldToChunk(-2000f, -2000f).ToKey() == "chk_00_00", "WorldToChunk(-2000,-2000) == chk_00_00");
            assert(w.WorldToChunk(-1f, -1f).ToKey() == "chk_07_07", "WorldToChunk(-1,-1) == chk_07_07");
            assert(w.WorldToChunk(0f, 0f).ToKey() == "chk_08_08", "WorldToChunk(0,0) == chk_08_08");
            assert(w.WorldToChunk(255.9f, 255.9f).ToKey() == "chk_08_08", "WorldToChunk(255.9,255.9) == chk_08_08");
            assert(w.WorldToChunk(256f, 256f).ToKey() == "chk_09_09", "WorldToChunk(256,256) == chk_09_09");
            assert(w.WorldToChunk(1999.9f, 1999.9f).ToKey() == "chk_15_15", "WorldToChunk(1999.9,1999.9) == chk_15_15");

            // Positive: Hero Car Lay-by & Concave CM-Cafe & Nav references
            assert(heroLayBy != null && heroSpawn != null, "Hero Car Lay-by and Spawn_HeroVehicle anchor exist");
            var layByCenter = CityGeometryMath.PolygonCentroid(heroLayBy.polygonXZ);
            assert(Math.Abs(layByCenter.x - (-28f)) < 0.01f && Math.Abs(100f - layByCenter.y - 10f) < 0.01f,
                "Hero Car Lay-by center (-28,90) is 10.0m south of Grand Central Blvd Z=100");
            assert(cmCafe != null && cmCafeFp != null && cmCafeFp.isConcave && cmCafeFp.obbToAreaRatio > 1.25f && cmCafe.collisionMode == (int)CollisionMode.CompoundBoxes,
                "Concave L-shape CM-Cafe uses CompoundBoxes (OBB/Area > 1.25)");

            var roadIdSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in manifest.roadSegments) roadIdSet.Add(r.id);
            bool routesValid = trafficRoutes != null && trafficRoutes.routes.Length >= 8;
            foreach (var tr in trafficRoutes.routes)
                if (!roadIdSet.Contains(tr.roadSegmentId) || tr.waypoints.Length < 2) routesValid = false;
            var pedNodeSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var n in pedPaths.nodes) pedNodeSet.Add(n.id);
            bool pedsValid = pedPaths != null && pedPaths.edges.Length >= 8;
            foreach (var e in pedPaths.edges)
                if (!pedNodeSet.Contains(e.fromNodeId) || !pedNodeSet.Contains(e.toNodeId) || e.widthM < 2.2f) pedsValid = false;
            assert(routesValid && pedsValid, "Decoupled traffic_routes.json & pedestrian_paths.json references valid");

            // --- Negative Tests (Injected Bugs MUST Be Caught!) ---
            // N1: Overlapping districts -> L1-DIST-01
            {
                var m = Clone(manifest);
                m.districts[2].boundsPolygonXZ = CityGeometryMath.RectToPolygonCCW(new RectXZDto(-600, 50, 200, 1200));
                assert(CityValidatorRunner.ValidateAll(m, chunks, pedPaths).HasRule("L1-DIST-01"), "NEG-01: Overlapping districts caught (L1-DIST-01)");
            }
            // N2: Non-marine building inside open sea -> L1-WATER-01
            {
                var c = Clone(chunks);
                c[0].buildingFootprints[0].polygonXZ = CityGeometryMath.RectToPolygonCCW(new RectXZDto(-1800, 0, -1760, 40));
                assert(CityValidatorRunner.ValidateAll(manifest, c, pedPaths).HasRule("L1-WATER-01"), "NEG-02: Building inside OpenSea caught (L1-WATER-01)");
            }
            // N3: Broken road profile ROW sum -> L1-ROAD-01
            {
                var m = Clone(manifest);
                m.roadProfiles[2].declaredRowWidthM = 27.0f;
                assert(CityValidatorRunner.ValidateAll(m, chunks, pedPaths).HasRule("L1-ROAD-01"), "NEG-03: Broken road ROW sum caught (L1-ROAD-01)");
            }
            // N4: Landmark anchor offset 30.1m (old Novara Spire (+40,+290) mismatch) -> L1-LM-01 Warning
            {
                var m = Clone(manifest);
                m.landmarks[0].footprintCentroidXZ = new Vec2Dto(40f, 290f);
                var rep = CityValidatorRunner.ValidateAll(m, chunks, pedPaths);
                assert(rep.HasRule("L1-LM-01") && rep.WarningCount >= 1, "NEG-04: Novara Spire (+40,+290) offset caught (L1-LM-01 Warning)");
            }
            // N5: Bowtie self-intersecting polygon -> L2-POLY-01
            {
                var c = Clone(chunks);
                c[0].buildingFootprints[0].polygonXZ = new[]
                {
                    new Vec2Dto(0, 0), new Vec2Dto(10, 10), new Vec2Dto(10, 0), new Vec2Dto(0, 10)
                };
                assert(CityValidatorRunner.ValidateAll(manifest, c, pedPaths).HasRule("L2-POLY-01"), "NEG-05: Bowtie self-intersecting polygon caught (L2-POLY-01)");
            }
            // N6: Clockwise water body polygon -> L2-POLY-01
            {
                var m = Clone(manifest);
                Array.Reverse(m.waterBodies[1].polygonXZ);
                assert(CityValidatorRunner.ValidateAll(m, chunks, pedPaths).HasRule("L2-POLY-01"), "NEG-06: CW water polygon winding caught (L2-POLY-01)");
            }
            // N7: Road endpoint gap 2.0m past outerRadius -> L2-ROAD-01
            {
                var m = Clone(manifest);
                m.roadSegments[0].controlPoints[1].x = 2.0f; // 16m away from (18,100), outerRadius=14
                assert(CityValidatorRunner.ValidateAll(m, chunks, pedPaths).HasRule("L2-ROAD-01"), "NEG-07: Road endpoint gap caught (L2-ROAD-01)");
            }
            // N8: Disconnected vehicle road island -> L2-ROAD-02
            {
                var m = Clone(manifest);
                var interList = new List<IntersectionDto>(m.intersections)
                {
                    new IntersectionDto { id = "int_iso_a", centerXYZ = new Vec3Dto(360, 2.5f, -30), outerRadiusM = 6f },
                    new IntersectionDto { id = "int_iso_b", centerXYZ = new Vec3Dto(390, 2.5f, -30), outerRadiusM = 6f }
                };
                var roadList = new List<RoadSegmentDto>(m.roadSegments)
                {
                    new RoadSegmentDto
                    {
                        id = "rs_island", roadClass = (int)RoadClass.Local, profileId = "loc_res_15_4",
                        fromIntersectionId = "int_iso_a", toIntersectionId = "int_iso_b",
                        controlPoints = new[] { new Vec3Dto(360, 2.5f, -30), new Vec3Dto(390, 2.5f, -30) },
                        derivedRowWidthM = 15.4f, speedLimitKmh = 35
                    }
                };
                m.intersections = interList.ToArray();
                m.roadSegments = roadList.ToArray();
                assert(CityValidatorRunner.ValidateAll(m, chunks, pedPaths).HasRule("L2-ROAD-02"), "NEG-08: Disconnected vehicle road island caught (L2-ROAD-02)");
            }
            // N9: Road control point inside open sea -> L2-ROAD-03
            {
                var m = Clone(manifest);
                m.roadSegments[0].controlPoints[0] = new Vec3Dto(-1600f, 2.5f, 100f);
                assert(CityValidatorRunner.ValidateAll(m, chunks, pedPaths).HasRule("L2-ROAD-03"), "NEG-09: Road point inside OpenSea caught (L2-ROAD-03)");
            }
            // N10: Concave CM-Cafe switched to SingleBox -> L2-COLL-01
            {
                var c = Clone(chunks);
                foreach (var chk in c)
                    foreach (var b in chk.buildings)
                        if (b.id == "CM-Cafe") b.collisionMode = (int)CollisionMode.SingleBox;
                assert(CityValidatorRunner.ValidateAll(manifest, c, pedPaths).HasRule("L2-COLL-01"), "NEG-10: Concave building with SingleBox caught (L2-COLL-01)");
            }
            // N11: Hero Car placed at old buggy (-21, +97) inside moving traffic lane -> L2-SW-01
            {
                var c = Clone(chunks);
                foreach (var chk in c)
                    foreach (var ps in chk.publicSpaces)
                        foreach (var ap in ps.anchorPoints)
                            if (ap.tag == "Spawn_HeroVehicle") ap.posXYZ = new Vec3Dto(-21f, 2.5f, 97f);
                assert(CityValidatorRunner.ValidateAll(manifest, c, pedPaths).HasRule("L2-SW-01"), "NEG-11: Hero Car at (-21,+97) inside traffic lane caught (L2-SW-01)");
            }
            // N12: Cross-chunk road missing clippedRoadSlices entry -> L2-CHK-02
            {
                var c = Clone(chunks);
                foreach (var chk in c)
                {
                    if (chk.chunkKey == "chk_08_08")
                    {
                        var filtered = new List<ClippedRoadSliceDto>();
                        foreach (var sl in chk.clippedRoadSlices)
                            if (sl.roadSegmentId != "rs_blvd_1") filtered.Add(sl);
                        chk.clippedRoadSlices = filtered.ToArray();
                    }
                }
                assert(CityValidatorRunner.ValidateAll(manifest, c, pedPaths).HasRule("L2-CHK-02"), "NEG-12: Missing clippedRoadSlices seam entry caught (L2-CHK-02)");
            }
            // N13: Narrow pedestrian walkway (1.5m < 2.2m) -> L2-SW-01
            {
                var p = Clone(pedPaths);
                p.edges[0].widthM = 1.5f;
                assert(CityValidatorRunner.ValidateAll(manifest, chunks, p).HasRule("L2-SW-01"), "NEG-13: Narrow pedestrian walkway 1.5m caught (L2-SW-01)");
            }
            // N14: Building overlapping Grand Central Blvd corridor -> L2-BLDG-01
            {
                var c = Clone(chunks);
                foreach (var chk in c)
                    foreach (var fp in chk.buildingFootprints)
                        if (fp.id == "fp_DT-T1")
                        {
                            var bad = new RectXZDto(-88f, 105f, -32f, 198f);
                            fp.polygonXZ = CityGeometryMath.RectToPolygonCCW(bad);
                            fp.boundingRectXZ = bad;
                        }
                assert(CityValidatorRunner.ValidateAll(manifest, c, pedPaths).HasRule("L2-BLDG-01"), "NEG-14: Building overlapping road corridor caught (L2-BLDG-01)");
            }

            // --- CityRoadMeshBuilder 500x500m Slice Geometry Verification ---
            Console.WriteLine("--- CityRoadMeshBuilder 500x500m Mesh Tests ---");
            CitySliceMeshBundle bundle = CityRoadMeshBuilder.Build(manifest, chunks);
            assert(bundle.Asphalt.TriangleCount >= 120, $"Slice Asphalt tris >= 120 (got {bundle.Asphalt.TriangleCount})");
            assert(bundle.Sidewalks.TriangleCount > 100, $"Slice Sidewalks tris > 100 (got {bundle.Sidewalks.TriangleCount})");
            assert(bundle.Medians.TriangleCount > 60, $"Slice Medians + Roundabout island tris > 60 (got {bundle.Medians.TriangleCount})");
            assert(bundle.CyclePath.TriangleCount > 20, $"Slice CyclePath tris > 20 (got {bundle.CyclePath.TriangleCount})");
            assert(bundle.SouqPaving.TriangleCount > 0, $"Slice SouqPaving tris > 0 (got {bundle.SouqPaving.TriangleCount})");
            assert(bundle.Markings.TriangleCount > 150, $"Slice Markings tris > 150 (got {bundle.Markings.TriangleCount})");
            assert(bundle.ParcelAprons.TriangleCount >= 50, $"Slice ParcelAprons tris >= 50 (got {bundle.ParcelAprons.TriangleCount})");
            assert(bundle.BoundaryWalls.TriangleCount >= 40, $"Slice villa BoundaryWalls tris >= 40 (got {bundle.BoundaryWalls.TriangleCount})");
            assert(bundle.RoadBarriers.TriangleCount >= 40, $"Slice RoadBarriers tris >= 40 (got {bundle.RoadBarriers.TriangleCount})");
            assert(bundle.DistantSkyline.TriangleCount > 400, $"Slice HLOD3 DistantSkyline tris > 400 (got {bundle.DistantSkyline.TriangleCount})");
            assert(bundle.Asphalt.HasValidUpwardNormals(0.95f), "Slice Asphalt normals strictly +Y");
            assert(bundle.Sidewalks.HasValidUpwardNormals(0.95f), "Slice Sidewalk top normals strictly +Y");
            assert(bundle.ParcelAprons.HasValidUpwardNormals(0.95f), "Slice ParcelAprons normals strictly +Y");
            assert(bundle.Medians.HasValidUpwardNormals(0.90f), "Slice Median & Roundabout island top normals strictly +Y");
            assert(bundle.CyclePath.HasValidUpwardNormals(0.95f), "Slice CyclePath top normals strictly +Y");
            assert(bundle.Markings.HasValidUpwardNormals(0.95f), "Slice Markings normals strictly +Y");
            assert(bundle.TrafficLoopWaypoints.Count >= 16, $"Traffic 500m loop waypoints >= 16 (got {bundle.TrafficLoopWaypoints.Count})");
            assert(bundle.StreetLampPositions.Count >= 16, $"Street lamp anchors >= 16 (got {bundle.StreetLampPositions.Count})");

            // Regression checks:
            // (a) NO sidewalk vertex may lie strictly inside Roundabout ring, Hero Car Lay-by, OR actual intersection asphalt cross!
            // (b) NO asphalt vertex may protrude out into any intersection's 4 corner sidewalk quadrants!
            var profMap = new Dictionary<string, RoadProfileDto>(StringComparer.Ordinal);
            foreach (var p in manifest.roadProfiles) profMap[p.profileId] = p;
            bool noSidewalkInRoad = true;
            for (int i = 0; i < bundle.Sidewalks.Vertices.Count; i++)
            {
                Vec3Dto v = bundle.Sidewalks.Vertices[i];
                if (v.x > -37.8f && v.x < -18.2f && v.z > 88.7f && v.z < 91.3f)
                {
                    Console.WriteLine($"    SIDEWALK IN LAY-BY: ({v.x:F2},{v.z:F2})");
                    noSidewalkInRoad = false;
                }
                float dr = (float)Math.Sqrt((v.x - 200f) * (v.x - 200f) + (v.z - 100f) * (v.z - 100f));
                if (dr < 15.8f)
                {
                    Console.WriteLine($"    SIDEWALK IN ROUNDABOUT: ({v.x:F2},{v.z:F2}) r={dr:F2}");
                    noSidewalkInRoad = false;
                }
                foreach (var inter in manifest.intersections)
                {
                    if (inter.type != (int)IntersectionType.FourWay && inter.type != (int)IntersectionType.TJunction) continue;
                    IntersectionCrossBounds cb = CityRoadMeshBuilder.ComputeIntersectionCross(manifest, inter, profMap);
                    float dx = Math.Abs(v.x - inter.centerXYZ.x);
                    float dz = Math.Abs(v.z - inter.centerXYZ.z);
                    bool inCenter = dx < cb.HalfX - 0.1f && dz < cb.HalfZ - 0.1f;
                    bool inWestArm = cb.HasWest && v.x < inter.centerXYZ.x - cb.HalfX + 0.1f && v.x > inter.centerXYZ.x - inter.outerRadiusM + 0.1f && dz < cb.HalfZ - 0.1f;
                    bool inEastArm = cb.HasEast && v.x > inter.centerXYZ.x + cb.HalfX - 0.1f && v.x < inter.centerXYZ.x + inter.outerRadiusM - 0.1f && dz < cb.HalfZ - 0.1f;
                    bool inSouthArm = cb.HasSouth && v.z < inter.centerXYZ.z - cb.HalfZ + 0.1f && v.z > inter.centerXYZ.z - inter.outerRadiusM + 0.1f && dx < cb.HalfX - 0.1f;
                    bool inNorthArm = cb.HasNorth && v.z > inter.centerXYZ.z + cb.HalfZ - 0.1f && v.z < inter.centerXYZ.z + inter.outerRadiusM - 0.1f && dx < cb.HalfX - 0.1f;
                    if (inCenter || inWestArm || inEastArm || inSouthArm || inNorthArm)
                    {
                        Console.WriteLine($"    SIDEWALK IN INTERSECTION {inter.id}: ({v.x:F2},{v.z:F2})");
                        noSidewalkInRoad = false;
                    }
                }
            }
            assert(noSidewalkInRoad, "Zero sidewalk/curb vertices cut across ANY intersection cross, roundabout, or Hero Car Lay-by");

            bool noCornerAsphaltOverhang = true;
            for (int i = 0; i < bundle.Asphalt.Vertices.Count; i++)
            {
                Vec3Dto v = bundle.Asphalt.Vertices[i];
                foreach (var inter in manifest.intersections)
                {
                    if (inter.type != (int)IntersectionType.FourWay && inter.type != (int)IntersectionType.TJunction) continue;
                    IntersectionCrossBounds cb = CityRoadMeshBuilder.ComputeIntersectionCross(manifest, inter, profMap);
                    float dx = Math.Abs(v.x - inter.centerXYZ.x);
                    float dz = Math.Abs(v.z - inter.centerXYZ.z);
                    if (dx > cb.HalfX + 0.1f && dx < inter.outerRadiusM - 0.1f && dz > cb.HalfZ + 0.1f && dz < inter.outerRadiusM - 0.1f)
                    {
                        Console.WriteLine($"    ASPHALT CORNER OVERHANG {inter.id}: ({v.x:F2},{v.z:F2})");
                        noCornerAsphaltOverhang = false;
                    }
                }
            }
            assert(noCornerAsphaltOverhang, "Zero intersection asphalt vertices overhang into corner sidewalk quadrants");

            // Check HLOD3 skyline surrounds slice at pushed-back distance (515..820m)
            float sMinX = float.MaxValue, sMaxX = float.MinValue, sMaxZ = float.MinValue;
            foreach (var v in bundle.DistantSkyline.Vertices)
            {
                if (v.x < sMinX) sMinX = v.x;
                if (v.x > sMaxX) sMaxX = v.x;
                if (v.z > sMaxZ) sMaxZ = v.z;
            }
            assert(sMinX < -300f && sMaxX > 650f && sMaxZ > 650f, $"HLOD3 skyline pushed back cleanly (X[{sMinX:F0}..{sMaxX:F0}], maxZ={sMaxZ:F0})");
        }
    }
}
