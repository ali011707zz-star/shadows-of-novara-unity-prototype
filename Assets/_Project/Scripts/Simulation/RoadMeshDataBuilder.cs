using System;
using System.Collections.Generic;

namespace Novara.Simulation
{
    public sealed class GeneratedMeshData
    {
        public List<Vec3> Vertices { get; } = new List<Vec3>();
        public List<Vec3> Normals { get; } = new List<Vec3>();
        public List<Vec2> UVs { get; } = new List<Vec2>();
        public List<int> Triangles { get; } = new List<int>();

        public int TriangleCount => Triangles.Count / 3;

        public void AddQuad(Vec3 v0, Vec3 v1, Vec3 v2, Vec3 v3, Vec3 normal, Vec2 uv0, Vec2 uv1, Vec2 uv2, Vec2 uv3)
        {
            int b = Vertices.Count;
            Vertices.Add(v0); Vertices.Add(v1); Vertices.Add(v2); Vertices.Add(v3);
            Normals.Add(normal); Normals.Add(normal); Normals.Add(normal); Normals.Add(normal);
            UVs.Add(uv0); UVs.Add(uv1); UVs.Add(uv2); UVs.Add(uv3);

            // Unity left-handed CW winding viewed from +Y looking down
            Triangles.Add(b);     Triangles.Add(b + 1); Triangles.Add(b + 2);
            Triangles.Add(b);     Triangles.Add(b + 2); Triangles.Add(b + 3);
        }

        public bool HasValidWindingUpward()
        {
            if (Triangles.Count < 3) return false;
            int upward = 0;
            int total = 0;
            for (int i = 0; i + 2 < Triangles.Count; i += 3)
            {
                Vec3 a = Vertices[Triangles[i]];
                Vec3 b = Vertices[Triangles[i + 1]];
                Vec3 c = Vertices[Triangles[i + 2]];
                Vec3 cross = Vec3.Cross(b - a, c - a);
                if (cross.LengthSquared < 1e-8f) continue;
                total++;
                if (cross.Y > -0.15f) upward++;
            }
            return total > 0 && (upward / (float)total) >= 0.85f;
        }
    }

    public sealed class RoadNetworkMeshBundle
    {
        public GeneratedMeshData Asphalt { get; } = new GeneratedMeshData();
        public GeneratedMeshData Sidewalks { get; } = new GeneratedMeshData();
        public GeneratedMeshData Markings { get; } = new GeneratedMeshData();
        public List<Vec2> SampledLoopCenterline { get; } = new List<Vec2>();
        public List<Vec2> SampledOuterRingCenterline { get; } = new List<Vec2>();
        public List<List<Vec2>> SampledTrafficRoutes { get; } = new List<List<Vec2>>();
    }

    /// <summary>
    /// Pure C# road network builder generating multi-district asphalt ribbons,
    /// highway lanes, roundabouts, raised sidewalks, curbs, and zebra crosswalks.
    /// </summary>
    public static class RoadMeshDataBuilder
    {
        public static List<Vec2> SampleCatmullRom(IReadOnlyList<Vec2> control, bool closed, int samplesPerSegment)
        {
            var result = new List<Vec2>();
            if (control == null || control.Count < 2) return result;

            int count = control.Count;
            int segments = closed ? count : count - 1;
            samplesPerSegment = Math.Max(2, samplesPerSegment);

            for (int i = 0; i < segments; i++)
            {
                Vec2 p0 = closed ? control[(i - 1 + count) % count] : control[Math.Max(0, i - 1)];
                Vec2 p1 = control[i];
                Vec2 p2 = closed ? control[(i + 1) % count] : control[i + 1];
                Vec2 p3 = closed ? control[(i + 2) % count] : control[Math.Min(count - 1, i + 2)];

                for (int s = 0; s < samplesPerSegment; s++)
                {
                    float t = s / (float)samplesPerSegment;
                    result.Add(EvalCatmullRom(p0, p1, p2, p3, t));
                }
            }
            if (!closed)
                result.Add(control[control.Count - 1]);

            return result;
        }

        private static Vec2 EvalCatmullRom(Vec2 p0, Vec2 p1, Vec2 p2, Vec2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            float x = 0.5f * ((2f * p1.X) + (-p0.X + p2.X) * t
                + (2f * p0.X - 5f * p1.X + 4f * p2.X - p3.X) * t2
                + (-p0.X + 3f * p1.X - 3f * p2.X + p3.X) * t3);
            float y = 0.5f * ((2f * p1.Y) + (-p0.Y + p2.Y) * t
                + (2f * p0.Y - 5f * p1.Y + 4f * p2.Y - p3.Y) * t2
                + (-p0.Y + 3f * p1.Y - 3f * p2.Y + p3.Y) * t3);
            return new Vec2(x, y);
        }

        public static RoadNetworkMeshBundle Build(CityLayoutData layout)
        {
            var bundle = new RoadNetworkMeshBundle();
            float curbH = CityLayoutData.CurbHeight;

            foreach (var road in layout.Roads)
            {
                int density = road.RoadClass switch
                {
                    RoadClass.Roundabout => 2,
                    RoadClass.CurvedLoop => 4,
                    RoadClass.Highway => 5,
                    _ => 12
                };

                var pts = SampleCatmullRom(road.ControlPoints, road.IsClosedLoop, density);
                if (road.RoadClass == RoadClass.CurvedLoop)
                {
                    bundle.SampledLoopCenterline.AddRange(pts);
                    bundle.SampledTrafficRoutes.Add(new List<Vec2>(pts));
                }
                else if (road.RoadClass == RoadClass.Highway)
                {
                    bundle.SampledOuterRingCenterline.AddRange(pts);
                    bundle.SampledTrafficRoutes.Add(new List<Vec2>(pts));
                }

                AppendRoadRibbon(pts, road, curbH, layout, bundle);
            }

            // Add an extra mid-city figure loop along North/South Avenues + Corniche + West Garden
            var midCityCircuit = new List<Vec2>
            {
                new Vec2(-200f, 200f), new Vec2(0f, 200f), new Vec2(200f, 200f), new Vec2(360f, 200f),
                new Vec2(360f, 0f), new Vec2(360f, -200f), new Vec2(200f, -200f), new Vec2(0f, -200f),
                new Vec2(-200f, -200f), new Vec2(-200f, -34f), new Vec2(-200f, 34f)
            };
            bundle.SampledTrafficRoutes.Add(SampleCatmullRom(midCityCircuit, true, 4));

            // Rounded anti-Z-fighting intersection aprons & crosswalks
            foreach (var center in layout.IntersectionCenters)
            {
                bool isMain = MathF.Abs(center.X) < 1f && MathF.Abs(center.Y) < 1f;
                bool isGridCore = MathF.Abs(center.X) <= 361f && MathF.Abs(center.Y) <= 201f;
                float r = isMain ? 9.4f : (isGridCore ? 8.2f : 9.6f);
                float y = isMain ? 0.032f : 0.0295f;
                AppendDisc(bundle.Asphalt, center, r, y, 20);
                if (isMain || (MathF.Abs(center.X) <= 201f && MathF.Abs(center.Y) <= 201f && (MathF.Abs(center.X) < 1f || MathF.Abs(center.Y) < 1f)))
                    AppendCrosswalks(bundle.Markings, center, r - 1.2f, 10.0f, 0.038f);
            }

            // Roundabout landscaped curb island discs
            foreach (var rc in layout.RoundaboutCenters)
            {
                float islandR = CityLayoutData.RoundaboutRadius - CityLayoutData.RoundaboutRoadWidth * 0.5f - 0.15f;
                AppendDisc(bundle.Sidewalks, rc, islandR, curbH + 0.02f, 24);
            }

            return bundle;
        }

        private static void AppendRoadRibbon(List<Vec2> pts, RoadDefinition road, float curbH,
            CityLayoutData layout, RoadNetworkMeshBundle bundle)
        {
            int count = pts.Count;
            if (count < 2) return;

            float hw = road.Width * 0.5f;
            float sw = road.SidewalkWidth;
            float y = road.SurfaceY;
            float markY = y + 0.006f;
            float accumDist = 0f;
            int segCount = road.IsClosedLoop ? count : count - 1;
            bool isRoundabout = road.RoadClass == RoadClass.Roundabout;

            for (int i = 0; i < segCount; i++)
            {
                int next = (i + 1) % count;
                int prev = (i - 1 + count) % count;
                int after = (i + 2) % count;

                Vec2 pA = pts[i];
                Vec2 pB = pts[next];
                float segLen = Vec2.Distance(pA, pB);
                if (segLen < 0.05f) continue;

                Vec2 tA = road.IsClosedLoop || i > 0 ? (pB - pts[prev]).Normalized : (pB - pA).Normalized;
                Vec2 tB = road.IsClosedLoop || next < count - 1 ? (pts[after] - pA).Normalized : (pB - pA).Normalized;

                Vec2 rA = new Vec2(tA.Y, -tA.X);
                Vec2 rB = new Vec2(tB.Y, -tB.X);

                Vec2 aL = pA - rA * hw;
                Vec2 aR = pA + rA * hw;
                Vec2 bL = pB - rB * hw;
                Vec2 bR = pB + rB * hw;

                float v0 = accumDist * 0.16f;
                float v1 = (accumDist + segLen) * 0.16f;

                bundle.Asphalt.AddQuad(
                    new Vec3(aL.X, y, aL.Y), new Vec3(bL.X, y, bL.Y),
                    new Vec3(bR.X, y, bR.Y), new Vec3(aR.X, y, aR.Y),
                    new Vec3(0f, 1f, 0f),
                    new Vec2(0f, v0), new Vec2(0f, v1), new Vec2(1f, v1), new Vec2(1f, v0));

                Vec2 mid = (pA + pB) * 0.5f;
                bool inJunction = !isRoundabout && layout.IsPointInIntersection(mid.X, mid.Y, 9.2f);
                if (!inJunction)
                {
                    if (!isRoundabout)
                    {
                        AppendSidewalkAndCurb(bundle.Sidewalks, aL, bL, rA, rB, -1f, sw, y, curbH, v0, v1, road, layout);
                        AppendSidewalkAndCurb(bundle.Sidewalks, aR, bR, rA, rB, 1f, sw, y, curbH, v0, v1, road, layout);
                    }
                    else
                    {
                        // Outer sidewalk around roundabout only where spokes don't enter
                        AppendSidewalkAndCurb(bundle.Sidewalks, aR, bR, rA, rB, 1f, sw, y, curbH, v0, v1, road, layout);
                    }

                    bool isDoubleCenter = road.RoadClass == RoadClass.Arterial || road.RoadClass == RoadClass.Highway;
                    if (isDoubleCenter)
                    {
                        AppendStripe(bundle.Markings, pA - rA * 0.16f, pB - rB * 0.16f, rA, rB, 0.08f, markY, v0, v1);
                        AppendStripe(bundle.Markings, pA + rA * 0.16f, pB + rB * 0.16f, rA, rB, 0.08f, markY, v0, v1);
                        // Extra dashed lane lines on wide 4-lane boulevards & highways
                        if (((int)(accumDist / 4.0f) % 2) == 0)
                        {
                            float laneOff = hw * 0.50f;
                            AppendStripe(bundle.Markings, pA - rA * laneOff, pB - rB * laneOff, rA, rB, 0.07f, markY, v0, v1);
                            AppendStripe(bundle.Markings, pA + rA * laneOff, pB + rB * laneOff, rA, rB, 0.07f, markY, v0, v1);
                        }
                    }
                    else if (((int)(accumDist / 3.5f) % 2) == 0)
                    {
                        AppendStripe(bundle.Markings, pA, pB, rA, rB, 0.09f, markY, v0, v1);
                    }

                    // Outer crisp white edge lines
                    AppendStripe(bundle.Markings, pA - rA * (hw - 0.35f), pB - rB * (hw - 0.35f), rA, rB, 0.08f, markY, v0, v1);
                    AppendStripe(bundle.Markings, pA + rA * (hw - 0.35f), pB + rB * (hw - 0.35f), rA, rB, 0.08f, markY, v0, v1);
                }

                accumDist += segLen;
            }
        }

        private static void AppendSidewalkAndCurb(GeneratedMeshData mesh, Vec2 edgeA, Vec2 edgeB,
            Vec2 rA, Vec2 rB, float sideSign, float sw, float roadY, float curbH,
            float v0, float v1, RoadDefinition road, CityLayoutData layout)
        {
            Vec2 outA = edgeA + rA * (sideSign * sw);
            Vec2 outB = edgeB + rB * (sideSign * sw);
            Vec2 testMid = (edgeA + edgeB + outA + outB) * 0.25f;

            // Never place sidewalks across any other road or junction apron
            if (layout.IsPointOnRoadMatching(testMid.X, testMid.Y, 1.0f, road.Name))
                return;
            if (road.RoadClass != RoadClass.Roundabout && layout.IsPointInIntersection(testMid.X, testMid.Y, 8.6f))
                return;

            Vec2 topEdgeA = edgeA + rA * (sideSign * 0.04f);
            Vec2 topEdgeB = edgeB + rB * (sideSign * 0.04f);

            if (sideSign < 0f)
            {
                mesh.AddQuad(
                    new Vec3(outA.X, curbH, outA.Y), new Vec3(outB.X, curbH, outB.Y),
                    new Vec3(topEdgeB.X, curbH, topEdgeB.Y), new Vec3(topEdgeA.X, curbH, topEdgeA.Y),
                    new Vec3(0f, 1f, 0f),
                    new Vec2(0f, v0), new Vec2(0f, v1), new Vec2(1f, v1), new Vec2(1f, v0));

                mesh.AddQuad(
                    new Vec3(topEdgeA.X, curbH, topEdgeA.Y), new Vec3(topEdgeB.X, curbH, topEdgeB.Y),
                    new Vec3(edgeB.X, roadY, edgeB.Y), new Vec3(edgeA.X, roadY, edgeA.Y),
                    new Vec3(rA.X, 0.25f, rA.Y).Normalized,
                    new Vec2(0f, v0), new Vec2(0f, v1), new Vec2(0.15f, v1), new Vec2(0.15f, v0));
            }
            else
            {
                mesh.AddQuad(
                    new Vec3(topEdgeA.X, curbH, topEdgeA.Y), new Vec3(topEdgeB.X, curbH, topEdgeB.Y),
                    new Vec3(outB.X, curbH, outB.Y), new Vec3(outA.X, curbH, outA.Y),
                    new Vec3(0f, 1f, 0f),
                    new Vec2(0f, v0), new Vec2(0f, v1), new Vec2(1f, v1), new Vec2(1f, v0));

                mesh.AddQuad(
                    new Vec3(edgeA.X, roadY, edgeA.Y), new Vec3(edgeB.X, roadY, edgeB.Y),
                    new Vec3(topEdgeB.X, curbH, topEdgeB.Y), new Vec3(topEdgeA.X, curbH, topEdgeA.Y),
                    new Vec3(-rA.X, 0.25f, -rA.Y).Normalized,
                    new Vec2(0f, v0), new Vec2(0f, v1), new Vec2(0.15f, v1), new Vec2(0.15f, v0));
            }
        }

        private static void AppendStripe(GeneratedMeshData mesh, Vec2 pA, Vec2 pB, Vec2 rA, Vec2 rB,
            float halfW, float y, float v0, float v1)
        {
            Vec2 aL = pA - rA * halfW;
            Vec2 aR = pA + rA * halfW;
            Vec2 bL = pB - rB * halfW;
            Vec2 bR = pB + rB * halfW;

            mesh.AddQuad(
                new Vec3(aL.X, y, aL.Y), new Vec3(bL.X, y, bL.Y),
                new Vec3(bR.X, y, bR.Y), new Vec3(aR.X, y, aR.Y),
                new Vec3(0f, 1f, 0f),
                new Vec2(0f, v0), new Vec2(0f, v1), new Vec2(1f, v1), new Vec2(1f, v0));
        }

        private static void AppendDisc(GeneratedMeshData mesh, Vec2 center, float radius, float y, int segments)
        {
            int cIdx = mesh.Vertices.Count;
            mesh.Vertices.Add(new Vec3(center.X, y, center.Y));
            mesh.Normals.Add(new Vec3(0f, 1f, 0f));
            mesh.UVs.Add(new Vec2(0.5f, 0.5f));

            for (int i = 0; i <= segments; i++)
            {
                float a = (i / (float)segments) * MathF.PI * 2f;
                float cx = MathF.Cos(a);
                float cz = MathF.Sin(a);
                mesh.Vertices.Add(new Vec3(center.X + cx * radius, y, center.Y + cz * radius));
                mesh.Normals.Add(new Vec3(0f, 1f, 0f));
                mesh.UVs.Add(new Vec2(0.5f + cx * 0.5f, 0.5f + cz * 0.5f));
            }

            for (int i = 1; i <= segments; i++)
            {
                mesh.Triangles.Add(cIdx);
                mesh.Triangles.Add(cIdx + i + 1);
                mesh.Triangles.Add(cIdx + i);
            }
        }

        private static void AppendCrosswalks(GeneratedMeshData mesh, Vec2 center, float offset, float span, float y)
        {
            int stripes = 7;
            float stripeLen = 2.1f;
            float stripeHalfW = 0.24f;
            float spacing = span / (stripes + 1);

            for (int s = 1; s <= stripes; s++)
            {
                float d = -span * 0.5f + s * spacing;
                foreach (float side in new[] { -1f, 1f })
                {
                    float x0 = center.X + side * (offset - stripeLen * 0.5f);
                    float x1 = center.X + side * (offset + stripeLen * 0.5f);
                    float z0 = center.Y + d - stripeHalfW;
                    float z1 = center.Y + d + stripeHalfW;
                    mesh.AddQuad(
                        new Vec3(x0, y, z1), new Vec3(x1, y, z1),
                        new Vec3(x1, y, z0), new Vec3(x0, y, z0),
                        new Vec3(0f, 1f, 0f),
                        new Vec2(0f, 0f), new Vec2(1f, 0f), new Vec2(1f, 1f), new Vec2(0f, 1f));
                }

                foreach (float side in new[] { -1f, 1f })
                {
                    float z0 = center.Y + side * (offset - stripeLen * 0.5f);
                    float z1 = center.Y + side * (offset + stripeLen * 0.5f);
                    float x0 = center.X + d - stripeHalfW;
                    float x1 = center.X + d + stripeHalfW;
                    mesh.AddQuad(
                        new Vec3(x0, y, z0), new Vec3(x0, y, z1),
                        new Vec3(x1, y, z1), new Vec3(x1, y, z0),
                        new Vec3(0f, 1f, 0f),
                        new Vec2(0f, 0f), new Vec2(0f, 1f), new Vec2(1f, 1f), new Vec2(1f, 0f));
                }
            }
        }
    }
}
