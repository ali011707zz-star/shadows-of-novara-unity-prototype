using System;

namespace Novara.Simulation
{
    public readonly struct Vec2
    {
        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float LengthSquared => X * X + Y * Y;
        public float Length => MathF.Sqrt(LengthSquared);

        public Vec2 Normalized
        {
            get
            {
                float len = Length;
                return len > 1e-6f ? new Vec2(X / len, Y / len) : new Vec2(0f, 0f);
            }
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s);
        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;

        public override string ToString() => $"({X:F2}, {Y:F2})";
    }

    public readonly struct Vec3
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float LengthSquared => X * X + Y * Y + Z * Z;
        public float Length => MathF.Sqrt(LengthSquared);

        public Vec3 Normalized
        {
            get
            {
                float len = Length;
                return len > 1e-6f ? new Vec3(X / len, Y / len, Z / len) : new Vec3(0f, 1f, 0f);
            }
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float s) => new Vec3(a.X * s, a.Y * s, a.Z * s);
        public static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vec3 Cross(Vec3 a, Vec3 b) => new Vec3(
            a.Y * b.Z - a.Z * b.Y,
            a.Z * b.X - a.X * b.Z,
            a.X * b.Y - a.Y * b.X);

        public static float Distance(Vec3 a, Vec3 b) => (a - b).Length;
        public static Vec3 Lerp(Vec3 a, Vec3 b, float t) => new Vec3(
            a.X + (b.X - a.X) * t,
            a.Y + (b.Y - a.Y) * t,
            a.Z + (b.Z - a.Z) * t);

        public override string ToString() => $"({X:F2}, {Y:F2}, {Z:F2})";
    }

    public readonly struct ColorRGB
    {
        public readonly float R;
        public readonly float G;
        public readonly float B;

        public ColorRGB(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static ColorRGB Lerp(ColorRGB a, ColorRGB b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new ColorRGB(
                a.R + (b.R - a.R) * t,
                a.G + (b.G - a.G) * t,
                a.B + (b.B - a.B) * t);
        }
    }

    public readonly struct RectXZ
    {
        public readonly float CenterX;
        public readonly float CenterZ;
        public readonly float SizeX;
        public readonly float SizeZ;

        public RectXZ(float centerX, float centerZ, float sizeX, float sizeZ)
        {
            CenterX = centerX;
            CenterZ = centerZ;
            SizeX = sizeX;
            SizeZ = sizeZ;
        }

        public float MinX => CenterX - SizeX * 0.5f;
        public float MaxX => CenterX + SizeX * 0.5f;
        public float MinZ => CenterZ - SizeZ * 0.5f;
        public float MaxZ => CenterZ + SizeZ * 0.5f;

        public bool Overlaps(RectXZ other, float margin = 0f)
        {
            return (MinX - margin) < other.MaxX && (MaxX + margin) > other.MinX
                && (MinZ - margin) < other.MaxZ && (MaxZ + margin) > other.MinZ;
        }

        public bool Contains(float x, float z, float margin = 0f)
        {
            return x >= (MinX - margin) && x <= (MaxX + margin)
                && z >= (MinZ - margin) && z <= (MaxZ + margin);
        }
    }

    public readonly struct SectorCoord : IEquatable<SectorCoord>
    {
        public readonly int X;
        public readonly int Z;

        public SectorCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public bool Equals(SectorCoord other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is SectorCoord other && Equals(other);
        public override int GetHashCode() => (X * 73856093) ^ (Z * 19349663);
        public override string ToString() => $"Sector({X},{Z})";
    }

    public enum DistrictId
    {
        Downtown,
        BusinessStreet,
        Residential,
        PublicPlaza,
        Perimeter,
        MarinaCorniche,
        SuburbanHills,
        IndustrialPort,
        HighwayRing
    }

    public enum RoadClass
    {
        Arterial,
        Avenue,
        CurvedLoop,
        Highway,
        Roundabout
    }

    public enum BuildingArchetype
    {
        SupertallSpire,
        TwistingTower,
        CrescentTower,
        MarinaGlassTower,
        GlassDomeAtrium,
        CommercialOffice,
        BoulevardRow,
        SoukColonnade,
        RiadResidence,
        MedinaVilla,
        CourtyardApartment,
        CoastalPastelBlock
    }

    public enum PropKind
    {
        Fountain,
        BenchModern,
        BenchPark,
        LampStreet,
        LampClassic,
        TrafficLight,
        StopSign,
        Bollard,
        BusShelter,
        PlanterBox,
        PlanterRound,
        TrashBin,
        Hydrant,
        DatePalm,
        ElmTree,
        OakTree
    }

    public enum QualityTier
    {
        Performance = 0,
        Balanced = 1,
        Quality = 2
    }

    public enum TimeOfDayPreset
    {
        Day,
        Sunset,
        Night
    }

    public enum TrafficSignalAxis
    {
        NorthSouth,
        EastWest
    }

    public enum SignalColor
    {
        Red,
        Yellow,
        Green
    }
}
