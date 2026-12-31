using System;

namespace Novara.CityData
{
    public static class CityGeometryMath
    {
        public static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        public static bool IsFinite(Vec2Dto v) => IsFinite(v.x) && IsFinite(v.y);

        public static bool IsFinite(Vec3Dto v) => IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);

        public static float SignedArea(Vec2Dto[] poly)
        {
            if (poly == null || poly.Length < 3) return 0f;
            double sum = 0.0;
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                Vec2Dto a = poly[i];
                Vec2Dto b = poly[(i + 1) % n];
                sum += (double)a.x * b.y - (double)b.x * a.y;
            }
            return (float)(sum * 0.5);
        }

        public static float PolygonArea(Vec2Dto[] poly) => Math.Abs(SignedArea(poly));

        public static bool IsCCW(Vec2Dto[] poly) => SignedArea(poly) > 0f;

        public static Vec2Dto PolygonCentroid(Vec2Dto[] poly)
        {
            if (poly == null || poly.Length == 0) return new Vec2Dto(0f, 0f);
            float sa = SignedArea(poly);
            if (Math.Abs(sa) < 1e-5f)
            {
                double sx = 0.0, sy = 0.0;
                for (int i = 0; i < poly.Length; i++) { sx += poly[i].x; sy += poly[i].y; }
                return new Vec2Dto((float)(sx / poly.Length), (float)(sy / poly.Length));
            }
            double cx = 0.0, cy = 0.0;
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                Vec2Dto a = poly[i];
                Vec2Dto b = poly[(i + 1) % n];
                double cross = (double)a.x * b.y - (double)b.x * a.y;
                cx += (a.x + b.x) * cross;
                cy += (a.y + b.y) * cross;
            }
            double denom = 6.0 * sa;
            return new Vec2Dto((float)(cx / denom), (float)(cy / denom));
        }

        public static RectXZDto BoundingRect(Vec2Dto[] poly)
        {
            if (poly == null || poly.Length == 0) return new RectXZDto(0f, 0f, 0f, 0f);
            float minX = poly[0].x, maxX = poly[0].x;
            float minZ = poly[0].y, maxZ = poly[0].y;
            for (int i = 1; i < poly.Length; i++)
            {
                if (poly[i].x < minX) minX = poly[i].x;
                if (poly[i].x > maxX) maxX = poly[i].x;
                if (poly[i].y < minZ) minZ = poly[i].y;
                if (poly[i].y > maxZ) maxZ = poly[i].y;
            }
            return new RectXZDto(minX, minZ, maxX, maxZ);
        }

        public static Vec2Dto[] RectToPolygonCCW(RectXZDto r)
        {
            return new[]
            {
                new Vec2Dto(r.minX, r.minZ),
                new Vec2Dto(r.maxX, r.minZ),
                new Vec2Dto(r.maxX, r.maxZ),
                new Vec2Dto(r.minX, r.maxZ)
            };
        }

        public static bool PointInPolygon(float x, float z, Vec2Dto[] poly)
        {
            if (poly == null || poly.Length < 3) return false;
            bool inside = false;
            int n = poly.Length;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = poly[i].x, zi = poly[i].y;
                float xj = poly[j].x, zj = poly[j].y;
                bool crosses = ((zi > z) != (zj > z))
                    && (x < (xj - xi) * (z - zi) / ((zj - zi) + 1e-12f) + xi);
                if (crosses) inside = !inside;
            }
            return inside;
        }

        public static float PointToSegmentDistance(Vec2Dto p, Vec2Dto a, Vec2Dto b)
        {
            float dx = b.x - a.x;
            float dy = b.y - a.y;
            float lenSq = dx * dx + dy * dy;
            if (lenSq < 1e-10f)
            {
                return (float)Math.Sqrt((p.x - a.x) * (p.x - a.x) + (p.y - a.y) * (p.y - a.y));
            }
            float t = ((p.x - a.x) * dx + (p.y - a.y) * dy) / lenSq;
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;
            float px = a.x + t * dx;
            float py = a.y + t * dy;
            return (float)Math.Sqrt((p.x - px) * (p.x - px) + (p.y - py) * (p.y - py));
        }

        public static bool PointOnPolygonBoundary(float x, float z, Vec2Dto[] poly, float tol)
        {
            if (poly == null || poly.Length < 2) return false;
            Vec2Dto p = new Vec2Dto(x, z);
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                if (PointToSegmentDistance(p, poly[i], poly[(i + 1) % n]) <= tol)
                    return true;
            }
            return false;
        }

        public static bool PointInOrOnPolygon(float x, float z, Vec2Dto[] poly, float tol = 0.05f)
        {
            return PointInPolygon(x, z, poly) || PointOnPolygonBoundary(x, z, poly, tol);
        }

        private static float Orient(Vec2Dto a, Vec2Dto b, Vec2Dto c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }

        public static bool ProperSegmentsIntersect(Vec2Dto a, Vec2Dto b, Vec2Dto c, Vec2Dto d)
        {
            float o1 = Orient(a, b, c);
            float o2 = Orient(a, b, d);
            float o3 = Orient(c, d, a);
            float o4 = Orient(c, d, b);
            const float eps = 1e-4f;
            return ((o1 > eps && o2 < -eps) || (o1 < -eps && o2 > eps))
                && ((o3 > eps && o4 < -eps) || (o3 < -eps && o4 > eps));
        }

        public static bool PolygonSelfIntersects(Vec2Dto[] poly)
        {
            if (poly == null || poly.Length < 4) return false;
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                Vec2Dto a = poly[i];
                Vec2Dto b = poly[(i + 1) % n];
                for (int j = i + 2; j < n; j++)
                {
                    if (i == 0 && j == n - 1) continue;
                    Vec2Dto c = poly[j];
                    Vec2Dto d = poly[(j + 1) % n];
                    if (ProperSegmentsIntersect(a, b, c, d)) return true;
                }
            }
            return false;
        }

        public static bool RectsOverlap(RectXZDto a, RectXZDto b, float shrinkMargin = 0.01f)
        {
            float ox = Math.Min(a.maxX, b.maxX) - Math.Max(a.minX, b.minX);
            float oz = Math.Min(a.maxZ, b.maxZ) - Math.Max(a.minZ, b.minZ);
            return ox > shrinkMargin && oz > shrinkMargin;
        }

        public static float RectOverlapArea(RectXZDto a, RectXZDto b)
        {
            float ox = Math.Min(a.maxX, b.maxX) - Math.Max(a.minX, b.minX);
            float oz = Math.Min(a.maxZ, b.maxZ) - Math.Max(a.minZ, b.minZ);
            return (ox > 0f && oz > 0f) ? ox * oz : 0f;
        }

        public static bool PolygonsProperlyOverlap(Vec2Dto[] a, Vec2Dto[] b, float insetTol = 0.05f)
        {
            if (a == null || b == null || a.Length < 3 || b.Length < 3) return false;
            if (!RectsOverlap(BoundingRect(a), BoundingRect(b), insetTol)) return false;

            for (int i = 0; i < a.Length; i++)
                if (PointInPolygon(a[i].x, a[i].y, b) && !PointOnPolygonBoundary(a[i].x, a[i].y, b, insetTol))
                    return true;
            for (int i = 0; i < b.Length; i++)
                if (PointInPolygon(b[i].x, b[i].y, a) && !PointOnPolygonBoundary(b[i].x, b[i].y, a, insetTol))
                    return true;

            for (int i = 0; i < a.Length; i++)
                for (int j = 0; j < b.Length; j++)
                    if (ProperSegmentsIntersect(a[i], a[(i + 1) % a.Length], b[j], b[(j + 1) % b.Length]))
                        return true;

            Vec2Dto ca = PolygonCentroid(a);
            Vec2Dto cb = PolygonCentroid(b);
            if (PointInPolygon(ca.x, ca.y, b) && !PointOnPolygonBoundary(ca.x, ca.y, b, insetTol)) return true;
            if (PointInPolygon(cb.x, cb.y, a) && !PointOnPolygonBoundary(cb.x, cb.y, a, insetTol)) return true;
            return false;
        }

        public static float Distance2D(Vec2Dto a, Vec2Dto b)
        {
            float dx = a.x - b.x;
            float dy = a.y - b.y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public static float DistanceXZ(Vec3Dto a, Vec3Dto b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public static float AngleBetweenDeg(Vec2Dto v1, Vec2Dto v2)
        {
            float l1 = (float)Math.Sqrt(v1.x * v1.x + v1.y * v1.y);
            float l2 = (float)Math.Sqrt(v2.x * v2.x + v2.y * v2.y);
            if (l1 < 1e-6f || l2 < 1e-6f) return 0f;
            float cos = (v1.x * v2.x + v1.y * v2.y) / (l1 * l2);
            if (cos < -1f) cos = -1f;
            else if (cos > 1f) cos = 1f;
            return (float)(Math.Acos(cos) * (180.0 / Math.PI));
        }

        /// <summary>
        /// Unity Left-Handed clockwise rotation around +Y axis: (0°=+Z, 90°=+X, 180°=-Z, 270°=-X).
        /// </summary>
        public static Vec3Dto RotateY(Vec3Dto v, float rotYDeg)
        {
            double rad = rotYDeg * (Math.PI / 180.0);
            float c = (float)Math.Cos(rad);
            float s = (float)Math.Sin(rad);
            return new Vec3Dto(v.x * c + v.z * s, v.y, -v.x * s + v.z * c);
        }
    }
}
