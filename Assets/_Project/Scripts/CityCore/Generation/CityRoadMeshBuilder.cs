using System;
using System.Collections.Generic;
using Novara.CityData;

namespace Novara.CityCore.Generation
{
    public sealed class CoreMeshData
    {
        public readonly List<Vec3Dto> Vertices = new List<Vec3Dto>();
        public readonly List<Vec3Dto> Normals = new List<Vec3Dto>();
        public readonly List<Vec2Dto> UVs = new List<Vec2Dto>();
        public readonly List<int> Triangles = new List<int>();

        public int TriangleCount => Triangles.Count / 3;

        /// <summary>
        /// Unity Left-Handed winding: (a, b, c) faces outward along Cross(b-a, c-a).
        /// For +Y upward quad: a=backLeft, b=fwdLeft, c=fwdRight, d=backRight.
        /// </summary>
        public void AddQuad(
            Vec3Dto a, Vec3Dto b, Vec3Dto c, Vec3Dto d,
            Vec3Dto normal,
            Vec2Dto uvA, Vec2Dto uvB, Vec2Dto uvC, Vec2Dto uvD)
        {
            int idx = Vertices.Count;
            Vertices.Add(a);
            Vertices.Add(b);
            Vertices.Add(c);
            Vertices.Add(d);
            Normals.Add(normal);
            Normals.Add(normal);
            Normals.Add(normal);
            Normals.Add(normal);
            UVs.Add(uvA);
            UVs.Add(uvB);
            UVs.Add(uvC);
            UVs.Add(uvD);
            Triangles.Add(idx);
            Triangles.Add(idx + 1);
            Triangles.Add(idx + 2);
            Triangles.Add(idx);
            Triangles.Add(idx + 2);
            Triangles.Add(idx + 3);
        }

        public void AddBox(
            float minX, float minY, float minZ,
            float maxX, float maxY, float maxZ,
            float uvScale = 0.08f)
        {
            // Top (+Y)
            AddQuad(
                new Vec3Dto(minX, maxY, minZ), new Vec3Dto(minX, maxY, maxZ),
                new Vec3Dto(maxX, maxY, maxZ), new Vec3Dto(maxX, maxY, minZ),
                new Vec3Dto(0f, 1f, 0f),
                new Vec2Dto(minX * uvScale, minZ * uvScale), new Vec2Dto(minX * uvScale, maxZ * uvScale),
                new Vec2Dto(maxX * uvScale, maxZ * uvScale), new Vec2Dto(maxX * uvScale, minZ * uvScale));
            // Front (-Z)
            AddQuad(
                new Vec3Dto(minX, minY, minZ), new Vec3Dto(minX, maxY, minZ),
                new Vec3Dto(maxX, maxY, minZ), new Vec3Dto(maxX, minY, minZ),
                new Vec3Dto(0f, 0f, -1f),
                new Vec2Dto(minX * uvScale, minY * uvScale), new Vec2Dto(minX * uvScale, maxY * uvScale),
                new Vec2Dto(maxX * uvScale, maxY * uvScale), new Vec2Dto(maxX * uvScale, minY * uvScale));
            // Back (+Z)
            AddQuad(
                new Vec3Dto(maxX, minY, maxZ), new Vec3Dto(maxX, maxY, maxZ),
                new Vec3Dto(minX, maxY, maxZ), new Vec3Dto(minX, minY, maxZ),
                new Vec3Dto(0f, 0f, 1f),
                new Vec2Dto(maxX * uvScale, minY * uvScale), new Vec2Dto(maxX * uvScale, maxY * uvScale),
                new Vec2Dto(minX * uvScale, maxY * uvScale), new Vec2Dto(minX * uvScale, minY * uvScale));
            // Left (-X)
            AddQuad(
                new Vec3Dto(minX, minY, maxZ), new Vec3Dto(minX, maxY, maxZ),
                new Vec3Dto(minX, maxY, minZ), new Vec3Dto(minX, minY, minZ),
                new Vec3Dto(-1f, 0f, 0f),
                new Vec2Dto(maxZ * uvScale, minY * uvScale), new Vec2Dto(maxZ * uvScale, maxY * uvScale),
                new Vec2Dto(minZ * uvScale, maxY * uvScale), new Vec2Dto(minZ * uvScale, minY * uvScale));
            // Right (+X)
            AddQuad(
                new Vec3Dto(maxX, minY, minZ), new Vec3Dto(maxX, maxY, minZ),
                new Vec3Dto(maxX, maxY, maxZ), new Vec3Dto(maxX, minY, maxZ),
                new Vec3Dto(1f, 0f, 0f),
                new Vec2Dto(minZ * uvScale, minY * uvScale), new Vec2Dto(minZ * uvScale, maxY * uvScale),
                new Vec2Dto(maxZ * uvScale, maxY * uvScale), new Vec2Dto(maxZ * uvScale, minY * uvScale));
        }

        public void AddFlatStrip(
            Vec2Dto start, Vec2Dto end,
            float leftOffset, float rightOffset,
            float y, float uvTileMeters,
            float arcBaseM = 0f)
        {
            float dx = end.x - start.x;
            float dz = end.y - start.y;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 0.05f) return;
            float fx = dx / len, fz = dz / len;
            // Unity left-handed right vector for forward (fx, fz): (fz, -fx)
            float rx = fz, rz = -fx;

            Vec2Dto aL = new Vec2Dto(start.x + rx * leftOffset, start.y + rz * leftOffset);
            Vec2Dto bL = new Vec2Dto(end.x + rx * leftOffset, end.y + rz * leftOffset);
            Vec2Dto bR = new Vec2Dto(end.x + rx * rightOffset, end.y + rz * rightOffset);
            Vec2Dto aR = new Vec2Dto(start.x + rx * rightOffset, start.y + rz * rightOffset);

            float u0 = leftOffset / uvTileMeters;
            float u1 = rightOffset / uvTileMeters;
            float v0 = arcBaseM / uvTileMeters;
            float v1 = (arcBaseM + len) / uvTileMeters;

            AddQuad(
                new Vec3Dto(aL.x, y, aL.y), new Vec3Dto(bL.x, y, bL.y),
                new Vec3Dto(bR.x, y, bR.y), new Vec3Dto(aR.x, y, aR.y),
                new Vec3Dto(0f, 1f, 0f),
                new Vec2Dto(u0, v0), new Vec2Dto(u0, v1),
                new Vec2Dto(u1, v1), new Vec2Dto(u1, v0));
        }

        public void AddRaisedSlabStrip(
            Vec2Dto start, Vec2Dto end,
            float leftOffset, float rightOffset,
            float baseY, float topY,
            float uvTileMeters,
            bool addLeftCurb = true,
            bool addRightCurb = true)
        {
            float dx = end.x - start.x;
            float dz = end.y - start.y;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 0.05f) return;

            AddFlatStrip(start, end, leftOffset, rightOffset, topY, uvTileMeters, 0f);

            float fx = dx / len, fz = dz / len;
            float rx = fz, rz = -fx;
            float v0 = 0f, v1 = len / uvTileMeters;
            float ch = (topY - baseY) / uvTileMeters;

            if (addLeftCurb)
            {
                Vec2Dto sL = new Vec2Dto(start.x + rx * leftOffset, start.y + rz * leftOffset);
                Vec2Dto eL = new Vec2Dto(end.x + rx * leftOffset, end.y + rz * leftOffset);
                Vec3Dto nL = new Vec3Dto(-rx, 0f, -rz);
                AddQuad(
                    new Vec3Dto(eL.x, baseY, eL.y), new Vec3Dto(eL.x, topY, eL.y),
                    new Vec3Dto(sL.x, topY, sL.y), new Vec3Dto(sL.x, baseY, sL.y),
                    nL,
                    new Vec2Dto(v1, 0f), new Vec2Dto(v1, ch),
                    new Vec2Dto(v0, ch), new Vec2Dto(v0, 0f));
            }
            if (addRightCurb)
            {
                Vec2Dto sR = new Vec2Dto(start.x + rx * rightOffset, start.y + rz * rightOffset);
                Vec2Dto eR = new Vec2Dto(end.x + rx * rightOffset, end.y + rz * rightOffset);
                Vec3Dto nR = new Vec3Dto(rx, 0f, rz);
                AddQuad(
                    new Vec3Dto(sR.x, baseY, sR.y), new Vec3Dto(sR.x, topY, sR.y),
                    new Vec3Dto(eR.x, topY, eR.y), new Vec3Dto(eR.x, baseY, eR.y),
                    nR,
                    new Vec2Dto(v0, 0f), new Vec2Dto(v0, ch),
                    new Vec2Dto(v1, ch), new Vec2Dto(v1, 0f));
            }

            // Cap start & end ends cleanly
            Vec2Dto sLeft = new Vec2Dto(start.x + rx * leftOffset, start.y + rz * leftOffset);
            Vec2Dto sRight = new Vec2Dto(start.x + rx * rightOffset, start.y + rz * rightOffset);
            Vec2Dto eLeft = new Vec2Dto(end.x + rx * leftOffset, end.y + rz * leftOffset);
            Vec2Dto eRight = new Vec2Dto(end.x + rx * rightOffset, end.y + rz * rightOffset);
            float w = Math.Abs(rightOffset - leftOffset) / uvTileMeters;
            AddQuad(
                new Vec3Dto(sLeft.x, baseY, sLeft.y), new Vec3Dto(sLeft.x, topY, sLeft.y),
                new Vec3Dto(sRight.x, topY, sRight.y), new Vec3Dto(sRight.x, baseY, sRight.y),
                new Vec3Dto(-fx, 0f, -fz),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, ch), new Vec2Dto(w, ch), new Vec2Dto(w, 0f));
            AddQuad(
                new Vec3Dto(eRight.x, baseY, eRight.y), new Vec3Dto(eRight.x, topY, eRight.y),
                new Vec3Dto(eLeft.x, topY, eLeft.y), new Vec3Dto(eLeft.x, baseY, eLeft.y),
                new Vec3Dto(fx, 0f, fz),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, ch), new Vec2Dto(w, ch), new Vec2Dto(w, 0f));
        }

        public bool HasValidUpwardNormals(float minDot = 0.9f)
        {
            for (int i = 0; i < Triangles.Count; i += 3)
            {
                Vec3Dto a = Vertices[Triangles[i]];
                Vec3Dto b = Vertices[Triangles[i + 1]];
                Vec3Dto c = Vertices[Triangles[i + 2]];
                Vec3Dto n = Normals[Triangles[i]];
                if (n.y < minDot) continue;
                float ux = b.x - a.x, uy = b.y - a.y, uz = b.z - a.z;
                float vx = c.x - a.x, vy = c.y - a.y, vz = c.z - a.z;
                float cx = uy * vz - uz * vy;
                float cy = uz * vx - ux * vz;
                float cz = ux * vy - uy * vx;
                float len = (float)Math.Sqrt(cx * cx + cy * cy + cz * cz);
                if (len < 1e-6f) continue;
                if (cy / len < minDot) return false;
            }
            return true;
        }
    }

    public sealed class CitySliceMeshBundle
    {
        public readonly CoreMeshData Asphalt = new CoreMeshData();
        public readonly CoreMeshData Sidewalks = new CoreMeshData();
        public readonly CoreMeshData Medians = new CoreMeshData();
        public readonly CoreMeshData CyclePath = new CoreMeshData();
        public readonly CoreMeshData Markings = new CoreMeshData();
        public readonly CoreMeshData SouqPaving = new CoreMeshData();
        public readonly CoreMeshData ParcelAprons = new CoreMeshData();
        public readonly CoreMeshData BoundaryWalls = new CoreMeshData();
        public readonly CoreMeshData RoadBarriers = new CoreMeshData();
        public readonly CoreMeshData DistantSkyline = new CoreMeshData();
        public readonly List<Vec2Dto> TrafficLoopWaypoints = new List<Vec2Dto>();
        public readonly List<Vec3Dto> StreetLampPositions = new List<Vec3Dto>();
    }

    public readonly struct IntersectionCrossBounds
    {
        public readonly float HalfX;
        public readonly float HalfZ;
        public readonly bool HasEast;
        public readonly bool HasWest;
        public readonly bool HasNorth;
        public readonly bool HasSouth;

        public IntersectionCrossBounds(float halfX, float halfZ, bool hasEast, bool hasWest, bool hasNorth, bool hasSouth)
        {
            HalfX = halfX;
            HalfZ = halfZ;
            HasEast = hasEast;
            HasWest = hasWest;
            HasNorth = hasNorth;
            HasSouth = hasSouth;
        }
    }

    /// <summary>
    /// Pure-C# deterministic mesh builder driven directly by Novara.CityData (city_manifest.json + chunks).
    /// Eliminates crossing curbs, intersection corner overhangs, bare sand parcel gaps, and stretched UVs.
    /// Zero UnityEngine dependencies (C# 9 / .NET Standard 2.1).
    /// </summary>
    public static class CityRoadMeshBuilder
    {
        public const float RoadY = 2.50f;
        public const float MarkingsY = 2.518f;
        public const float CycleY = 2.58f;
        public const float ApronY = 2.59f;
        public const float SouqY = 2.60f;
        public const float SidewalkY = 2.65f;
        public const float CurbBaseY = 2.48f;

        private const float AsphaltTileM = 6.0f;
        private const float SidewalkTileM = 3.0f;
        private const float MedianTileM = 4.0f;
        private const float ApronTileM = 4.5f;

        public static IntersectionCrossBounds ComputeIntersectionCross(
            CityManifestDto manifest, IntersectionDto inter, Dictionary<string, RoadProfileDto> profMap)
        {
            float halfX = 5.2f;
            float halfZ = 5.2f;
            bool hasE = false, hasW = false, hasN = false, hasS = false;
            if (manifest.roadSegments != null)
            {
                foreach (var rs in manifest.roadSegments)
                {
                    if (rs.controlPoints == null || rs.controlPoints.Length < 2) continue;
                    if (!profMap.TryGetValue(rs.profileId, out var prof)) continue;
                    if (prof.roadClass == (int)RoadClass.Pedestrian) continue;

                    bool atFrom = rs.fromIntersectionId == inter.id;
                    bool atTo = rs.toIntersectionId == inter.id;
                    if (!atFrom && !atTo) continue;

                    Vec3Dto pA = atFrom ? rs.controlPoints[0] : rs.controlPoints[rs.controlPoints.Length - 1];
                    Vec3Dto pB = atFrom ? rs.controlPoints[rs.controlPoints.Length - 1] : rs.controlPoints[0];
                    float dx = pB.x - pA.x;
                    float dz = pB.z - pA.z;
                    float hw = prof.ComputeCarriagewayWidth() * 0.5f + Math.Max(prof.parkingLeftM, prof.parkingRightM);

                    if (Math.Abs(dx) >= Math.Abs(dz))
                    {
                        if (dx > 0f) hasE = true; else hasW = true;
                        if (hw > halfZ) halfZ = hw;
                    }
                    else
                    {
                        if (dz > 0f) hasN = true; else hasS = true;
                        if (hw > halfX) halfX = hw;
                    }
                }
            }
            float maxR = Math.Max(2.0f, inter.outerRadiusM - 0.5f);
            halfX = Math.Min(halfX, maxR);
            halfZ = Math.Min(halfZ, maxR);
            return new IntersectionCrossBounds(halfX, halfZ, hasE, hasW, hasN, hasS);
        }

        public static CitySliceMeshBundle Build(CityManifestDto manifest, CityChunkDto[] chunks = null)
        {
            var bundle = new CitySliceMeshBundle();
            if (manifest == null) return bundle;

            var profMap = new Dictionary<string, RoadProfileDto>(StringComparer.Ordinal);
            if (manifest.roadProfiles != null)
                foreach (var p in manifest.roadProfiles) profMap[p.profileId] = p;

            var intMap = new Dictionary<string, IntersectionDto>(StringComparer.Ordinal);
            if (manifest.intersections != null)
                foreach (var inter in manifest.intersections) intMap[inter.id] = inter;

            // Collect Lay-by parking rects so sidewalks step cleanly behind them
            var layByRects = new List<RectXZDto>();
            if (chunks != null)
            {
                foreach (var chk in chunks)
                {
                    if (chk.parkingAreas == null) continue;
                    foreach (var pk in chk.parkingAreas)
                    {
                        if (pk.kind == (int)ParkingKind.LayBy)
                            layByRects.Add(CityGeometryMath.BoundingRect(pk.polygonXZ));
                    }
                }
            }

            // 1. Intersections: tight cross asphalt strictly matching intersecting roads + 4 raised corner sidewalk quadrants
            if (manifest.intersections != null)
            {
                foreach (var inter in manifest.intersections)
                {
                    if (inter.type == (int)IntersectionType.Roundabout
                        || inter.type == (int)IntersectionType.PedestrianCrossing)
                        continue;

                    if (inter.type == (int)IntersectionType.DeadEnd)
                    {
                        AppendRoadEndBarrier(bundle, manifest, inter, profMap);
                        continue;
                    }

                    AppendTightIntersection(bundle, manifest, inter, profMap);
                }
            }

            // 2. Roundabout annulus rings + landscaped inner island (arc-length UVs, zero stretching!)
            if (manifest.roundabouts != null)
            {
                foreach (var rb in manifest.roundabouts)
                    AppendRoundabout(bundle, rb);
            }

            // 3. Road segments trimmed cleanly against intersection outerRadiusM
            if (manifest.roadSegments != null)
            {
                foreach (var rs in manifest.roadSegments)
                {
                    if (rs.controlPoints == null || rs.controlPoints.Length < 2) continue;
                    if (!profMap.TryGetValue(rs.profileId, out var prof)) continue;
                    intMap.TryGetValue(rs.fromIntersectionId, out var fInt);
                    intMap.TryGetValue(rs.toIntersectionId, out var tInt);

                    AppendRoadSegment(bundle, rs, prof, fInt, tInt, layByRects);
                }
            }

            // 4. Dedicated recessed Hero Car Lay-by bay asphalt + rear sidewalk + stall border
            foreach (var lb in layByRects)
                AppendLayBy(bundle, lb);

            // 5. Paved parcel aprons & low villa courtyard perimeter walls (eliminates bare tan sand gaps!)
            if (chunks != null)
                AppendParcelApronsAndWalls(bundle, chunks);

            // 6. Build clean loop waypoints for TrafficManager
            BuildTrafficLoopWaypoints(bundle.TrafficLoopWaypoints);

            // 7. Build distant UV-mapped HLOD3 skyline backdrop ring (1 draw call, soft atmospheric haze fade!)
            BuildDistantSkylineRing(bundle.DistantSkyline);

            return bundle;
        }

        private static void AppendTightIntersection(
            CitySliceMeshBundle bundle,
            CityManifestDto manifest,
            IntersectionDto inter,
            Dictionary<string, RoadProfileDto> profMap)
        {
            IntersectionCrossBounds cb = ComputeIntersectionCross(manifest, inter, profMap);
            float cx = inter.centerXYZ.x;
            float cz = inter.centerXYZ.z;
            float r = inter.outerRadiusM;
            float hx = cb.HalfX;
            float hz = cb.HalfZ;

            // Central crossing box
            AddAsphaltQuad(bundle.Asphalt, cx - hx, cz - hz, cx + hx, cz + hz);

            // Extend ONLY the arms that actually connect (T-junction closed side gets a clean continuous sidewalk curb!)
            if (cb.HasWest) AddAsphaltQuad(bundle.Asphalt, cx - r, cz - hz, cx - hx, cz + hz);
            else AddSidewalkCornerSlab(bundle.Sidewalks, cx - r, cz - hz, cx - hx, cz + hz, addNorth: false, addSouth: false, addEast: true, addWest: false);

            if (cb.HasEast) AddAsphaltQuad(bundle.Asphalt, cx + hx, cz - hz, cx + r, cz + hz);
            else AddSidewalkCornerSlab(bundle.Sidewalks, cx + hx, cz - hz, cx + r, cz + hz, addNorth: false, addSouth: false, addEast: false, addWest: true);

            if (cb.HasSouth) AddAsphaltQuad(bundle.Asphalt, cx - hx, cz - r, cx + hx, cz - hz);
            else AddSidewalkCornerSlab(bundle.Sidewalks, cx - hx, cz - r, cx + hx, cz - hz, addNorth: true, addSouth: false, addEast: false, addWest: false);

            if (cb.HasNorth) AddAsphaltQuad(bundle.Asphalt, cx - hx, cz + hz, cx + hx, cz + r);
            else AddSidewalkCornerSlab(bundle.Sidewalks, cx - hx, cz + hz, cx + hx, cz + r, addNorth: false, addSouth: true, addEast: false, addWest: false);

            // 4 corner sidewalk quadrants fill the square outside the road cross cleanly (zero overhang corners!)
            AddSidewalkCornerSlab(bundle.Sidewalks, cx - r, cz - r, cx - hx, cz - hz, addNorth: cb.HasWest, addSouth: false, addEast: cb.HasSouth, addWest: false);
            AddSidewalkCornerSlab(bundle.Sidewalks, cx + hx, cz - r, cx + r, cz - hz, addNorth: cb.HasEast, addSouth: false, addEast: false, addWest: cb.HasSouth);
            AddSidewalkCornerSlab(bundle.Sidewalks, cx - r, cz + hz, cx - hx, cz + r, addNorth: false, addSouth: cb.HasWest, addEast: cb.HasNorth, addWest: false);
            AddSidewalkCornerSlab(bundle.Sidewalks, cx + hx, cz + hz, cx + r, cz + r, addNorth: false, addSouth: cb.HasEast, addEast: false, addWest: cb.HasNorth);
        }

        private static void AddAsphaltQuad(CoreMeshData mesh, float minX, float minZ, float maxX, float maxZ)
        {
            if (maxX - minX < 0.05f || maxZ - minZ < 0.05f) return;
            mesh.AddQuad(
                new Vec3Dto(minX, RoadY, minZ), new Vec3Dto(minX, RoadY, maxZ),
                new Vec3Dto(maxX, RoadY, maxZ), new Vec3Dto(maxX, RoadY, minZ),
                new Vec3Dto(0f, 1f, 0f),
                new Vec2Dto(minX / AsphaltTileM, minZ / AsphaltTileM),
                new Vec2Dto(minX / AsphaltTileM, maxZ / AsphaltTileM),
                new Vec2Dto(maxX / AsphaltTileM, maxZ / AsphaltTileM),
                new Vec2Dto(maxX / AsphaltTileM, minZ / AsphaltTileM));
        }

        private static void AddSidewalkCornerSlab(
            CoreMeshData mesh, float minX, float minZ, float maxX, float maxZ,
            bool addNorth, bool addSouth, bool addEast, bool addWest)
        {
            if (maxX - minX < 0.05f || maxZ - minZ < 0.05f) return;
            mesh.AddQuad(
                new Vec3Dto(minX, SidewalkY, minZ), new Vec3Dto(minX, SidewalkY, maxZ),
                new Vec3Dto(maxX, SidewalkY, maxZ), new Vec3Dto(maxX, SidewalkY, minZ),
                new Vec3Dto(0f, 1f, 0f),
                new Vec2Dto(minX / SidewalkTileM, minZ / SidewalkTileM),
                new Vec2Dto(minX / SidewalkTileM, maxZ / SidewalkTileM),
                new Vec2Dto(maxX / SidewalkTileM, maxZ / SidewalkTileM),
                new Vec2Dto(maxX / SidewalkTileM, minZ / SidewalkTileM));

            float ch = (SidewalkY - CurbBaseY) / SidewalkTileM;
            if (addSouth)
                mesh.AddQuad(
                    new Vec3Dto(minX, CurbBaseY, minZ), new Vec3Dto(minX, SidewalkY, minZ),
                    new Vec3Dto(maxX, SidewalkY, minZ), new Vec3Dto(maxX, CurbBaseY, minZ),
                    new Vec3Dto(0f, 0f, -1f),
                    new Vec2Dto(minX / SidewalkTileM, 0f), new Vec2Dto(minX / SidewalkTileM, ch),
                    new Vec2Dto(maxX / SidewalkTileM, ch), new Vec2Dto(maxX / SidewalkTileM, 0f));
            if (addNorth)
                mesh.AddQuad(
                    new Vec3Dto(maxX, CurbBaseY, maxZ), new Vec3Dto(maxX, SidewalkY, maxZ),
                    new Vec3Dto(minX, SidewalkY, maxZ), new Vec3Dto(minX, CurbBaseY, maxZ),
                    new Vec3Dto(0f, 0f, 1f),
                    new Vec2Dto(maxX / SidewalkTileM, 0f), new Vec2Dto(maxX / SidewalkTileM, ch),
                    new Vec2Dto(minX / SidewalkTileM, ch), new Vec2Dto(minX / SidewalkTileM, 0f));
            if (addWest)
                mesh.AddQuad(
                    new Vec3Dto(minX, CurbBaseY, maxZ), new Vec3Dto(minX, SidewalkY, maxZ),
                    new Vec3Dto(minX, SidewalkY, minZ), new Vec3Dto(minX, CurbBaseY, minZ),
                    new Vec3Dto(-1f, 0f, 0f),
                    new Vec2Dto(maxZ / SidewalkTileM, 0f), new Vec2Dto(maxZ / SidewalkTileM, ch),
                    new Vec2Dto(minZ / SidewalkTileM, ch), new Vec2Dto(minZ / SidewalkTileM, 0f));
            if (addEast)
                mesh.AddQuad(
                    new Vec3Dto(maxX, CurbBaseY, minZ), new Vec3Dto(maxX, SidewalkY, minZ),
                    new Vec3Dto(maxX, SidewalkY, maxZ), new Vec3Dto(maxX, CurbBaseY, maxZ),
                    new Vec3Dto(1f, 0f, 0f),
                    new Vec2Dto(minZ / SidewalkTileM, 0f), new Vec2Dto(minZ / SidewalkTileM, ch),
                    new Vec2Dto(maxZ / SidewalkTileM, ch), new Vec2Dto(maxZ / SidewalkTileM, 0f));
        }

        private static void AppendRoadEndBarrier(
            CitySliceMeshBundle bundle,
            CityManifestDto manifest,
            IntersectionDto inter,
            Dictionary<string, RoadProfileDto> profMap)
        {
            if (manifest.roadSegments == null) return;
            foreach (var rs in manifest.roadSegments)
            {
                if (rs.controlPoints == null || rs.controlPoints.Length < 2) continue;
                if (!profMap.TryGetValue(rs.profileId, out var prof)) continue;
                if (prof.roadClass == (int)RoadClass.Pedestrian) continue;

                bool atFrom = rs.fromIntersectionId == inter.id;
                bool atTo = rs.toIntersectionId == inter.id;
                if (!atFrom && !atTo) continue;

                Vec3Dto pA = atFrom ? rs.controlPoints[0] : rs.controlPoints[rs.controlPoints.Length - 1];
                Vec3Dto pB = atFrom ? rs.controlPoints[rs.controlPoints.Length - 1] : rs.controlPoints[0];
                float dx = pB.x - pA.x;
                float dz = pB.z - pA.z;
                float len = (float)Math.Sqrt(dx * dx + dz * dz);
                if (len < 1f) continue;

                float halfW = prof.ComputeCarriagewayWidth() * 0.5f + Math.Max(prof.parkingLeftM, prof.parkingRightM) + 0.5f;
                float cx = inter.centerXYZ.x;
                float cz = inter.centerXYZ.z;
                if (Math.Abs(dx) >= Math.Abs(dz))
                {
                    float bx = cx + (dx > 0f ? 0.5f : -0.5f);
                    bundle.RoadBarriers.AddBox(bx - 0.35f, RoadY, cz - halfW, bx + 0.35f, RoadY + 0.95f, cz + halfW, 0.35f);
                    // Side end cap sidewalk lip
                    bundle.Sidewalks.AddQuad(
                        new Vec3Dto(cx - 1.2f, SidewalkY, cz - halfW - 1.5f), new Vec3Dto(cx - 1.2f, SidewalkY, cz + halfW + 1.5f),
                        new Vec3Dto(cx + 1.2f, SidewalkY, cz + halfW + 1.5f), new Vec3Dto(cx + 1.2f, SidewalkY, cz - halfW - 1.5f),
                        new Vec3Dto(0f, 1f, 0f),
                        new Vec2Dto(0f, 0f), new Vec2Dto(0f, 3f), new Vec2Dto(0.8f, 3f), new Vec2Dto(0.8f, 0f));
                }
                else
                {
                    float bz = cz + (dz > 0f ? 0.5f : -0.5f);
                    bundle.RoadBarriers.AddBox(cx - halfW, RoadY, bz - 0.35f, cx + halfW, RoadY + 0.95f, bz + 0.35f, 0.35f);
                    bundle.Sidewalks.AddQuad(
                        new Vec3Dto(cx - halfW - 1.5f, SidewalkY, cz - 1.2f), new Vec3Dto(cx - halfW - 1.5f, SidewalkY, cz + 1.2f),
                        new Vec3Dto(cx + halfW + 1.5f, SidewalkY, cz + 1.2f), new Vec3Dto(cx + halfW + 1.5f, SidewalkY, cz - 1.2f),
                        new Vec3Dto(0f, 1f, 0f),
                        new Vec2Dto(0f, 0f), new Vec2Dto(0.8f, 0f), new Vec2Dto(0.8f, 3f), new Vec2Dto(0f, 3f));
                }
            }
        }

        private static void AppendParcelApronsAndWalls(CitySliceMeshBundle bundle, CityChunkDto[] chunks)
        {
            foreach (var chk in chunks)
            {
                if (chk.buildings == null || chk.buildingFootprints == null) continue;
                var fpMap = new Dictionary<string, BuildingFootprintDto>(StringComparer.Ordinal);
                foreach (var fp in chk.buildingFootprints) fpMap[fp.id] = fp;

                foreach (var b in chk.buildings)
                {
                    if (!fpMap.TryGetValue(b.footprintId, out var fp)) continue;
                    RectXZDto br = fp.boundingRectXZ;
                    float pad = b.category == (int)BuildingCategory.Villa ? 2.5f : 5.5f;
                    float minX = br.minX - pad;
                    float maxX = br.maxX + pad;
                    float minZ = br.minZ - pad;
                    float maxZ = br.maxZ + pad;

                    bundle.ParcelAprons.AddQuad(
                        new Vec3Dto(minX, ApronY, minZ), new Vec3Dto(minX, ApronY, maxZ),
                        new Vec3Dto(maxX, ApronY, maxZ), new Vec3Dto(maxX, ApronY, minZ),
                        new Vec3Dto(0f, 1f, 0f),
                        new Vec2Dto(minX / ApronTileM, minZ / ApronTileM),
                        new Vec2Dto(minX / ApronTileM, maxZ / ApronTileM),
                        new Vec2Dto(maxX / ApronTileM, maxZ / ApronTileM),
                        new Vec2Dto(maxX / ApronTileM, minZ / ApronTileM));

                    // Low Gulf limestone garden walls around villa lots with a clear front driveway gap
                    if (b.category == (int)BuildingCategory.Villa)
                    {
                        const float wt = 0.28f;
                        const float wh = 0.95f;
                        float baseY = ApronY;
                        // Back wall (North or South) and side walls
                        bundle.BoundaryWalls.AddBox(minX, baseY, maxZ - wt, maxX, baseY + wh, maxZ, 0.25f);
                        bundle.BoundaryWalls.AddBox(minX, baseY, minZ, minX + wt, baseY + wh, maxZ, 0.25f);
                        bundle.BoundaryWalls.AddBox(maxX - wt, baseY, minZ, maxX, baseY + wh, maxZ, 0.25f);
                        // Front wall split leaving a 7m driveway/entry gap
                        float gap = 3.5f;
                        float midX = 0.5f * (minX + maxX);
                        if (midX - gap > minX + 1f)
                            bundle.BoundaryWalls.AddBox(minX, baseY, minZ, midX - gap, baseY + wh, minZ + wt, 0.25f);
                        if (maxX > midX + gap + 1f)
                            bundle.BoundaryWalls.AddBox(midX + gap, baseY, minZ, maxX, baseY + wh, minZ + wt, 0.25f);
                    }
                }
            }

            // Paved plaza apron under Novara Spire landmark (X[34..104], Z[262..334])
            bundle.ParcelAprons.AddQuad(
                new Vec3Dto(28f, ApronY, 256f), new Vec3Dto(28f, ApronY, 340f),
                new Vec3Dto(110f, ApronY, 340f), new Vec3Dto(110f, ApronY, 256f),
                new Vec3Dto(0f, 1f, 0f),
                new Vec2Dto(28f / ApronTileM, 256f / ApronTileM),
                new Vec2Dto(28f / ApronTileM, 340f / ApronTileM),
                new Vec2Dto(110f / ApronTileM, 340f / ApronTileM),
                new Vec2Dto(110f / ApronTileM, 256f / ApronTileM));
        }

        private static void AppendRoundabout(CitySliceMeshBundle bundle, RoundaboutDto rb)
        {
            const int segs = 36;
            float cx = rb.centerXYZ.x;
            float cz = rb.centerXYZ.z;
            float rIn = rb.innerIslandRadiusM;
            float rOut = rb.outerRadiusM + 0.25f;
            float rMid = 0.5f * (rIn + rb.outerRadiusM);

            for (int i = 0; i < segs; i++)
            {
                // Clockwise angles in XZ so (a, b, c) faces +Y in Unity LH coords
                double a0 = (i / (double)segs) * Math.PI * 2.0;
                double a1 = ((i + 1) / (double)segs) * Math.PI * 2.0;
                float c0 = (float)Math.Cos(a0), s0 = (float)Math.Sin(a0);
                float c1 = (float)Math.Cos(a1), s1 = (float)Math.Sin(a1);

                // Asphalt ring (world-space UVs = zero distortion)
                Vec3Dto pIn0 = new Vec3Dto(cx + c0 * rIn, RoadY, cz + s0 * rIn);
                Vec3Dto pOut0 = new Vec3Dto(cx + c0 * rOut, RoadY, cz + s0 * rOut);
                Vec3Dto pOut1 = new Vec3Dto(cx + c1 * rOut, RoadY, cz + s1 * rOut);
                Vec3Dto pIn1 = new Vec3Dto(cx + c1 * rIn, RoadY, cz + s1 * rIn);
                bundle.Asphalt.AddQuad(
                    pIn0, pIn1, pOut1, pOut0,
                    new Vec3Dto(0f, 1f, 0f),
                    new Vec2Dto(pIn0.x / AsphaltTileM, pIn0.z / AsphaltTileM),
                    new Vec2Dto(pIn1.x / AsphaltTileM, pIn1.z / AsphaltTileM),
                    new Vec2Dto(pOut1.x / AsphaltTileM, pOut1.z / AsphaltTileM),
                    new Vec2Dto(pOut0.x / AsphaltTileM, pOut0.z / AsphaltTileM));

                // Inner island cap (raised +0.15m) + curb wall
                Vec3Dto capC = new Vec3Dto(cx, SidewalkY, cz);
                Vec3Dto cap0 = new Vec3Dto(cx + c0 * rIn, SidewalkY, cz + s0 * rIn);
                Vec3Dto cap1 = new Vec3Dto(cx + c1 * rIn, SidewalkY, cz + s1 * rIn);
                bundle.Medians.AddQuad(
                    capC, cap1, cap0, capC,
                    new Vec3Dto(0f, 1f, 0f),
                    new Vec2Dto(cx / MedianTileM, cz / MedianTileM),
                    new Vec2Dto(cap1.x / MedianTileM, cap1.z / MedianTileM),
                    new Vec2Dto(cap0.x / MedianTileM, cap0.z / MedianTileM),
                    new Vec2Dto(cx / MedianTileM, cz / MedianTileM));

                float nx = (c0 + c1) * 0.5f;
                float nz = (s0 + s1) * 0.5f;
                bundle.Medians.AddQuad(
                    new Vec3Dto(cx + c0 * rIn, CurbBaseY, cz + s0 * rIn),
                    new Vec3Dto(cx + c0 * rIn, SidewalkY, cz + s0 * rIn),
                    new Vec3Dto(cx + c1 * rIn, SidewalkY, cz + s1 * rIn),
                    new Vec3Dto(cx + c1 * rIn, CurbBaseY, cz + s1 * rIn),
                    new Vec3Dto(nx, 0f, nz),
                    new Vec2Dto(0f, 0f), new Vec2Dto(0f, 0.06f), new Vec2Dto(0.35f, 0.06f), new Vec2Dto(0.35f, 0f));

                // Dashed ring lane divider at rMid
                if (i % 2 == 0)
                {
                    float hw = 0.08f;
                    bundle.Markings.AddQuad(
                        new Vec3Dto(cx + c0 * (rMid - hw), MarkingsY, cz + s0 * (rMid - hw)),
                        new Vec3Dto(cx + c1 * (rMid - hw), MarkingsY, cz + s1 * (rMid - hw)),
                        new Vec3Dto(cx + c1 * (rMid + hw), MarkingsY, cz + s1 * (rMid + hw)),
                        new Vec3Dto(cx + c0 * (rMid + hw), MarkingsY, cz + s0 * (rMid + hw)),
                        new Vec3Dto(0f, 1f, 0f),
                        new Vec2Dto(0f, 0f), new Vec2Dto(0f, 1f), new Vec2Dto(1f, 1f), new Vec2Dto(1f, 0f));
                }
            }
        }

        private static void AppendRoadSegment(
            CitySliceMeshBundle bundle,
            RoadSegmentDto rs,
            RoadProfileDto prof,
            IntersectionDto fromInt,
            IntersectionDto toInt,
            List<RectXZDto> layByRects)
        {
            Vec2Dto rawA = new Vec2Dto(rs.controlPoints[0].x, rs.controlPoints[0].z);
            Vec2Dto rawB = new Vec2Dto(rs.controlPoints[rs.controlPoints.Length - 1].x, rs.controlPoints[rs.controlPoints.Length - 1].z);
            float dx = rawB.x - rawA.x;
            float dz = rawB.y - rawA.y;
            float fullLen = (float)Math.Sqrt(dx * dx + dz * dz);
            if (fullLen < 0.5f) return;
            float fx = dx / fullLen, fz = dz / fullLen;
            float rx = fz, rz = -fx;

            float trimA = GetTrim(fromInt, prof.roadClass == (int)RoadClass.Pedestrian);
            float trimB = GetTrim(toInt, prof.roadClass == (int)RoadClass.Pedestrian);
            if (trimA + trimB >= fullLen - 0.5f) return;

            Vec2Dto a = new Vec2Dto(rawA.x + fx * trimA, rawA.y + fz * trimA);
            Vec2Dto b = new Vec2Dto(rawB.x - fx * trimB, rawB.y - fz * trimB);
            float segLen = fullLen - trimA - trimB;

            // Pedestrian Souq Alley (no vehicles, warm paved surface)
            if (prof.roadClass == (int)RoadClass.Pedestrian)
            {
                float hw = prof.declaredRowWidthM * 0.5f;
                bundle.SouqPaving.AddRaisedSlabStrip(a, b, -hw, hw, CurbBaseY, SouqY, SidewalkTileM);
                return;
            }

            float halfCarriage = prof.ComputeCarriagewayWidth() * 0.5f;
            float halfPkLeft = prof.parkingLeftM;
            float halfPkRight = prof.parkingRightM;
            float asphaltLeft = -(halfCarriage + halfPkLeft);
            float asphaltRight = halfCarriage + halfPkRight;

            // Asphalt deck (flat Y=2.50, continuous world-space UVs)
            bundle.Asphalt.AddFlatStrip(a, b, asphaltLeft, asphaltRight, RoadY, AsphaltTileM, trimA);

            // Median strip (Grand Central Blvd 3.0m & Civic Divider Ave 1.5m)
            if (prof.medianWidthM > 0.25f)
            {
                float hm = prof.medianWidthM * 0.5f;
                bundle.Medians.AddRaisedSlabStrip(a, b, -hm, hm, CurbBaseY, SidewalkY, MedianTileM);
            }

            // Dedicated CyclePath (North side of Grand Central Blvd: leftOffset when heading +X!)
            float swLeftStart = asphaltLeft;
            if (prof.cyclePathWidthM > 0.1f && prof.cycleSide == (int)CycleSide.North)
            {
                float buf = prof.bufferTotalM;
                // Heading +X: left vector is (0, +1) = North (+Z)!
                float cyInner = asphaltLeft - buf;
                float cyOuter = cyInner - prof.cyclePathWidthM;
                bundle.CyclePath.AddRaisedSlabStrip(a, b, cyOuter, cyInner, CurbBaseY, CycleY, 2.5f);
                swLeftStart = cyOuter;
            }

            // Left Sidewalk (skipped automatically if inside intersections because a..b is already trimmed!)
            if (prof.sidewalkLeftM > 0.1f)
            {
                float outL = swLeftStart - prof.sidewalkLeftM;
                AppendSidewalkWithLayByCutouts(bundle.Sidewalks, a, b, fx, fz, rx, rz, outL, swLeftStart, layByRects);
            }

            // Right Sidewalk (Hero Car Lay-by is on South side = right side when heading +X!)
            if (prof.sidewalkRightM > 0.1f)
            {
                float outR = asphaltRight + prof.sidewalkRightM;
                AppendSidewalkWithLayByCutouts(bundle.Sidewalks, a, b, fx, fz, rx, rz, asphaltRight, outR, layByRects);
            }

            // Road Markings: continuous white edge lines
            float edgeInset = 0.20f;
            bundle.Markings.AddFlatStrip(a, b, -halfCarriage + edgeInset, -halfCarriage + edgeInset + 0.14f, MarkingsY, 4.0f);
            bundle.Markings.AddFlatStrip(a, b, halfCarriage - edgeInset - 0.14f, halfCarriage - edgeInset, MarkingsY, 4.0f);

            // Lane dividers
            if (prof.medianWidthM > 0.25f)
            {
                // 2+2 divided road: dashed divider inside each half carriageway
                float laneCenter = prof.medianWidthM * 0.5f + prof.laneWidthM;
                AppendDashedLine(bundle.Markings, a, b, fx, fz, segLen, -laneCenter, 0.12f, 3.0f, 3.5f);
                AppendDashedLine(bundle.Markings, a, b, fx, fz, segLen, laneCenter, 0.12f, 3.0f, 3.5f);
            }
            else
            {
                // 2-lane undivided road: dashed centerline
                AppendDashedLine(bundle.Markings, a, b, fx, fz, segLen, 0f, 0.12f, 2.8f, 3.2f);
            }

            // Zebra crosswalks & stop bars at trimmed intersection ends
            if (fromInt != null && ContainsString(fromInt.crosswalkRoadIds, rs.id))
                AppendCrosswalkAndStopBar(bundle.Markings, a, fx, fz, 1f, halfCarriage - 0.4f);
            if (toInt != null && ContainsString(toInt.crosswalkRoadIds, rs.id))
                AppendCrosswalkAndStopBar(bundle.Markings, b, fx, fz, -1f, halfCarriage - 0.4f);

            // Street light positions along main roads (spaced cleanly by streetLightSpacingM)
            if (rs.streetLightSpacingM >= 16f)
            {
                int count = (int)Math.Floor(segLen / rs.streetLightSpacingM);
                for (int i = 1; i <= count; i++)
                {
                    float d = (i / (float)(count + 1)) * segLen;
                    float lx = a.x + fx * d;
                    float lz = a.y + fz * d;
                    float side = (i % 2 == 0) ? (asphaltRight + 0.85f) : (swLeftStart - 0.85f);
                    bundle.StreetLampPositions.Add(new Vec3Dto(lx + rx * side, SidewalkY, lz + rz * side));
                }
            }
        }

        private static void AppendSidewalkWithLayByCutouts(
            CoreMeshData mesh,
            Vec2Dto a, Vec2Dto b,
            float fx, float fz, float rx, float rz,
            float leftOffset, float rightOffset,
            List<RectXZDto> layByRects)
        {
            float segLen = (float)Math.Sqrt((b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y));
            float midOff = 0.5f * (leftOffset + rightOffset);
            float sx = a.x + rx * midOff;
            float sz = a.y + rz * midOff;
            float ex = b.x + rx * midOff;
            float ez = b.y + rz * midOff;

            // Check if any lay-by rect clips this sidewalk band along axis-aligned E-W / N-S
            if (Math.Abs(fx) > 0.99f && layByRects.Count > 0)
            {
                float minX = Math.Min(sx, ex);
                float maxX = Math.Max(sx, ex);
                float z0 = Math.Min(a.y + rz * leftOffset, a.y + rz * rightOffset);
                float z1 = Math.Max(a.y + rz * leftOffset, a.y + rz * rightOffset);
                foreach (var lb in layByRects)
                {
                    bool zHit = Math.Min(z1, lb.maxZ) - Math.Max(z0, lb.minZ) > 0.2f;
                    if (!zHit) continue;
                    float cMin = Math.Max(minX, lb.minX);
                    float cMax = Math.Min(maxX, lb.maxX);
                    if (cMax - cMin > 0.5f)
                    {
                        float t0 = fx > 0 ? (cMin - a.x) : (a.x - cMax);
                        float t1 = fx > 0 ? (cMax - a.x) : (a.x - cMin);
                        if (t0 > 0.5f)
                            mesh.AddRaisedSlabStrip(a, new Vec2Dto(a.x + fx * t0, a.y + fz * t0), leftOffset, rightOffset, CurbBaseY, SidewalkY, SidewalkTileM);
                        if (segLen - t1 > 0.5f)
                            mesh.AddRaisedSlabStrip(new Vec2Dto(a.x + fx * t1, a.y + fz * t1), b, leftOffset, rightOffset, CurbBaseY, SidewalkY, SidewalkTileM);
                        return;
                    }
                }
            }
            mesh.AddRaisedSlabStrip(a, b, leftOffset, rightOffset, CurbBaseY, SidewalkY, SidewalkTileM);
        }

        private static void AppendLayBy(CitySliceMeshBundle bundle, RectXZDto lb)
        {
            // Flush asphalt bay connected to Grand Central Blvd carriageway
            bundle.Asphalt.AddQuad(
                new Vec3Dto(lb.minX, RoadY, lb.minZ), new Vec3Dto(lb.minX, RoadY, lb.maxZ),
                new Vec3Dto(lb.maxX, RoadY, lb.maxZ), new Vec3Dto(lb.maxX, RoadY, lb.minZ),
                new Vec3Dto(0f, 1f, 0f),
                new Vec2Dto(lb.minX / AsphaltTileM, lb.minZ / AsphaltTileM),
                new Vec2Dto(lb.minX / AsphaltTileM, lb.maxZ / AsphaltTileM),
                new Vec2Dto(lb.maxX / AsphaltTileM, lb.maxZ / AsphaltTileM),
                new Vec2Dto(lb.maxX / AsphaltTileM, lb.minZ / AsphaltTileM));

            // Back sidewalk strip cleanly behind the lay-by (Z = 84.5..88.5)
            float backMinZ = lb.minZ - 4.0f;
            bundle.Sidewalks.AddRaisedSlabStrip(
                new Vec2Dto(lb.minX, lb.minZ - 2.0f), new Vec2Dto(lb.maxX, lb.minZ - 2.0f),
                -2.0f, 2.0f, CurbBaseY, SidewalkY, SidewalkTileM);

            // Crisp stall outline markings inside bay
            float midX = 0.5f * (lb.minX + lb.maxX);
            bundle.Markings.AddFlatStrip(new Vec2Dto(lb.minX + 0.1f, lb.minZ + 0.15f), new Vec2Dto(lb.maxX - 0.1f, lb.minZ + 0.15f), -0.07f, 0.07f, MarkingsY, 2f);
            bundle.Markings.AddFlatStrip(new Vec2Dto(lb.minX + 0.15f, lb.minZ + 0.1f), new Vec2Dto(lb.minX + 0.15f, lb.maxZ - 0.1f), -0.07f, 0.07f, MarkingsY, 2f);
            bundle.Markings.AddFlatStrip(new Vec2Dto(lb.maxX - 0.15f, lb.minZ + 0.1f), new Vec2Dto(lb.maxX - 0.15f, lb.maxZ - 0.1f), -0.07f, 0.07f, MarkingsY, 2f);
            bundle.Markings.AddFlatStrip(new Vec2Dto(midX, lb.minZ + 0.25f), new Vec2Dto(midX, lb.maxZ - 0.25f), -0.05f, 0.05f, MarkingsY, 2f);
        }

        private static void AppendDashedLine(
            CoreMeshData mesh,
            Vec2Dto a, Vec2Dto b, float fx, float fz, float segLen,
            float lateralOffset, float width, float dashLen, float gapLen)
        {
            float rx = fz, rz = -fx;
            float period = dashLen + gapLen;
            float dist = 1.5f;
            float hw = width * 0.5f;
            while (dist + dashLen < segLen - 1.5f)
            {
                Vec2Dto p0 = new Vec2Dto(a.x + fx * dist + rx * lateralOffset, a.y + fz * dist + rz * lateralOffset);
                Vec2Dto p1 = new Vec2Dto(a.x + fx * (dist + dashLen) + rx * lateralOffset, a.y + fz * (dist + dashLen) + rz * lateralOffset);
                mesh.AddFlatStrip(p0, p1, -hw, hw, MarkingsY, 2f);
                dist += period;
            }
        }

        private static void AppendCrosswalkAndStopBar(
            CoreMeshData mesh, Vec2Dto edgeCenter, float fx, float fz, float inwardDir, float halfWidth)
        {
            float rx = fz, rz = -fx;
            float dirX = fx * inwardDir, dirZ = fz * inwardDir;
            Vec2Dto cwBase = new Vec2Dto(edgeCenter.x + dirX * 1.4f, edgeCenter.y + dirZ * 1.4f);
            const float stripeW = 0.45f;
            const float pitch = 1.0f;
            for (float off = -halfWidth + stripeW; off <= halfWidth - stripeW; off += pitch)
            {
                Vec2Dto p0 = new Vec2Dto(cwBase.x + rx * off, cwBase.y + rz * off);
                Vec2Dto p1 = new Vec2Dto(p0.x + dirX * 2.4f, p0.y + dirZ * 2.4f);
                mesh.AddFlatStrip(p0, p1, -stripeW * 0.5f, stripeW * 0.5f, MarkingsY, 1f);
            }
            // Stop bar behind crosswalk
            Vec2Dto sb = new Vec2Dto(edgeCenter.x + dirX * 4.5f, edgeCenter.y + dirZ * 4.5f);
            Vec2Dto s0 = new Vec2Dto(sb.x - rx * halfWidth, sb.y - rz * halfWidth);
            Vec2Dto s1 = new Vec2Dto(sb.x + rx * halfWidth, sb.y + rz * halfWidth);
            mesh.AddFlatStrip(s0, s1, -0.18f, 0.18f, MarkingsY, 1f);
        }

        private static void BuildTrafficLoopWaypoints(List<Vec2Dto> outPts)
        {
            // Right-hand driving loop inside the 500x500m slice:
            // Grand Central Blvd EB (Z=94.75) -> Roundabout (200,100) CCW -> Local X=305 NB (X=306.5) -> Local Z=245 WB (Z=246.5) -> Downtown West St SB (X=16.375)
            outPts.Add(new Vec2Dto(28f, 94.75f));
            outPts.Add(new Vec2Dto(110f, 94.75f));
            outPts.Add(new Vec2Dto(180f, 94.75f));
            // Smooth roundabout south-east quadrant
            outPts.Add(new Vec2Dto(192f, 88.8f));
            outPts.Add(new Vec2Dto(205f, 89.2f));
            outPts.Add(new Vec2Dto(212f, 94.75f));
            // Continue east to Local X=305
            outPts.Add(new Vec2Dto(295f, 94.75f));
            outPts.Add(new Vec2Dto(306.5f, 108f));
            outPts.Add(new Vec2Dto(306.5f, 180f));
            outPts.Add(new Vec2Dto(306.5f, 236f));
            // West along Local Z=245
            outPts.Add(new Vec2Dto(295f, 246.5f));
            outPts.Add(new Vec2Dto(200f, 246.5f));
            outPts.Add(new Vec2Dto(105f, 246.5f));
            outPts.Add(new Vec2Dto(27f, 246.5f));
            // South along Downtown West St X=18
            outPts.Add(new Vec2Dto(16.375f, 236f));
            outPts.Add(new Vec2Dto(16.375f, 175f));
            outPts.Add(new Vec2Dto(16.375f, 114f));
            outPts.Add(new Vec2Dto(19.5f, 99f));
        }

        private static void AddSkylineTower(CoreMeshData mesh, float minX, float minY, float minZ, float maxX, float maxY, float maxZ, float uMax = 1f)
        {
            // Top cap sampled at upper roof dark tint (v = 0.96)
            mesh.AddQuad(
                new Vec3Dto(minX, maxY, minZ), new Vec3Dto(minX, maxY, maxZ),
                new Vec3Dto(maxX, maxY, maxZ), new Vec3Dto(maxX, maxY, minZ),
                new Vec3Dto(0f, 1f, 0f),
                new Vec2Dto(0f, 0.94f), new Vec2Dto(0f, 0.98f), new Vec2Dto(0.25f, 0.98f), new Vec2Dto(0.25f, 0.94f));
            // 4 walls: v=0 at ground haze, v=1 at tower top (Unity UV v=0 is bottom of PNG!)
            mesh.AddQuad(
                new Vec3Dto(minX, minY, minZ), new Vec3Dto(minX, maxY, minZ),
                new Vec3Dto(maxX, maxY, minZ), new Vec3Dto(maxX, minY, minZ),
                new Vec3Dto(0f, 0f, -1f),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, 1f), new Vec2Dto(uMax, 1f), new Vec2Dto(uMax, 0f));
            mesh.AddQuad(
                new Vec3Dto(maxX, minY, maxZ), new Vec3Dto(maxX, maxY, maxZ),
                new Vec3Dto(minX, maxY, maxZ), new Vec3Dto(minX, minY, maxZ),
                new Vec3Dto(0f, 0f, 1f),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, 1f), new Vec2Dto(uMax, 1f), new Vec2Dto(uMax, 0f));
            mesh.AddQuad(
                new Vec3Dto(minX, minY, maxZ), new Vec3Dto(minX, maxY, maxZ),
                new Vec3Dto(minX, maxY, minZ), new Vec3Dto(minX, minY, minZ),
                new Vec3Dto(-1f, 0f, 0f),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, 1f), new Vec2Dto(uMax, 1f), new Vec2Dto(uMax, 0f));
            mesh.AddQuad(
                new Vec3Dto(maxX, minY, minZ), new Vec3Dto(maxX, maxY, minZ),
                new Vec3Dto(maxX, maxY, maxZ), new Vec3Dto(maxX, minY, maxZ),
                new Vec3Dto(1f, 0f, 0f),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, 1f), new Vec2Dto(uMax, 1f), new Vec2Dto(uMax, 0f));
        }

        private static void BuildDistantSkylineRing(CoreMeshData skyline)
        {
            // Single batched ring of distant city towers around slice center (150, 150) at radius 515..820m
            const float cx = 150f, cz = 150f;
            int seed = 42;
            for (int i = 0; i < 64; i++)
            {
                float angle = (i / 64f) * (float)(Math.PI * 2.0);
                float cosA = (float)Math.Cos(angle);
                float sinA = (float)Math.Sin(angle);
                // Softer Gulf coastal opening to far West (-X)
                if (cosA < -0.82f) continue;

                seed = (seed * 1103515245 + 12345) & 0x7fffffff;
                float dist = 515f + (seed % 295);
                seed = (seed * 1103515245 + 12345) & 0x7fffffff;
                float w = 26f + (seed % 34);
                seed = (seed * 1103515245 + 12345) & 0x7fffffff;
                float d = 24f + (seed % 30);
                seed = (seed * 1103515245 + 12345) & 0x7fffffff;
                float h = (sinA > 0f ? 62f : 34f) + (seed % (sinA > 0f ? 118 : 54));

                float bx = cx + cosA * dist;
                float bz = cz + sinA * dist;
                float uTile = (i % 2 == 0) ? 1f : 0.75f;
                AddSkylineTower(skyline, bx - w * 0.5f, 2.4f, bz - d * 0.5f, bx + w * 0.5f, 2.4f + h, bz + d * 0.5f, uTile);
                if (h > 88f)
                {
                    AddSkylineTower(skyline, bx - w * 0.32f, 2.4f + h, bz - d * 0.32f, bx + w * 0.32f, 2.4f + h + 28f, bz + d * 0.32f, 0.5f);
                    if (h > 135f)
                        AddSkylineTower(skyline, bx - w * 0.14f, 2.4f + h + 28f, bz - d * 0.14f, bx + w * 0.14f, 2.4f + h + 56f, bz + d * 0.14f, 0.25f);
                }
            }
        }

        private static float GetTrim(IntersectionDto inter, bool isPed)
        {
            if (inter == null) return 0f;
            if (isPed) return 0f;
            if (inter.type == (int)IntersectionType.DeadEnd) return 0f;
            return inter.outerRadiusM;
        }

        private static bool ContainsString(string[] arr, string target)
        {
            if (arr == null) return false;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] == target) return true;
            return false;
        }
    }
}
