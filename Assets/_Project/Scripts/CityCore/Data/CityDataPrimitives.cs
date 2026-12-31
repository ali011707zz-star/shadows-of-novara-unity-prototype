using System;

namespace Novara.CityData
{
    [Serializable]
    public struct Vec2Dto
    {
        public float x;
        public float y;

        public Vec2Dto(float x, float y)
        {
            this.x = x;
            this.y = y;
        }
    }

    [Serializable]
    public struct Vec3Dto
    {
        public float x;
        public float y;
        public float z;

        public Vec3Dto(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
    }

    [Serializable]
    public struct QuatDto
    {
        public float x;
        public float y;
        public float z;
        public float w;

        public QuatDto(float x, float y, float z, float w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }

        public static QuatDto Identity => new QuatDto(0f, 0f, 0f, 1f);
    }

    [Serializable]
    public struct RectXZDto
    {
        public float minX;
        public float minZ;
        public float maxX;
        public float maxZ;

        public RectXZDto(float minX, float minZ, float maxX, float maxZ)
        {
            this.minX = minX;
            this.minZ = minZ;
            this.maxX = maxX;
            this.maxZ = maxZ;
        }

        public float Width => maxX - minX;
        public float Depth => maxZ - minZ;
        public float Area => Math.Max(0f, Width) * Math.Max(0f, Depth);
        public Vec2Dto Center => new Vec2Dto((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f);
    }

    [Serializable]
    public struct ChunkCoordDto
    {
        public int cx;
        public int cz;

        public ChunkCoordDto(int cx, int cz)
        {
            this.cx = cx;
            this.cz = cz;
        }

        public string ToKey() => $"chk_{cx:D2}_{cz:D2}";
    }

    public enum DistrictKind
    {
        Downtown = 0,
        Residential = 1,
        Commercial = 2,
        Industrial = 3,
        Port = 4,
        Waterfront = 5,
        OldTown = 6,
        Sea = 7,
        Buffer = 8,
        ExpansionReserve = 9
    }

    public enum RoadClass
    {
        Highway = 0,
        Primary = 1,
        Secondary = 2,
        Local = 3,
        Service = 4,
        Pedestrian = 5,
        Cycle = 6
    }

    public enum CycleSide
    {
        None = 0,
        North = 1,
        South = 2,
        East = 3,
        West = 4
    }

    public enum IntersectionType
    {
        DeadEnd = 0,
        TwoWayCurveJoin = 1,
        TJunction = 2,
        FourWay = 3,
        MultiLeg = 4,
        Roundabout = 5,
        PedestrianCrossing = 6
    }

    public enum IntersectionControl
    {
        None = 0,
        Yield = 1,
        StopSign = 2,
        TrafficLight = 3,
        RoundaboutPriority = 4
    }

    public enum ParcelRole
    {
        Building = 0,
        Plaza = 1,
        Park = 2,
        ParkingLot = 3,
        ServiceAlley = 4,
        GreenBuffer = 5,
        CoastalPromenade = 6,
        LandmarkPlot = 7
    }

    public enum BuildingCategory
    {
        Skyscraper = 0,
        Office = 1,
        ResidentialTower = 2,
        Apartment = 3,
        Villa = 4,
        ShopRow = 5,
        Restaurant = 6,
        Hotel = 7,
        Warehouse = 8,
        Industrial = 9,
        Public = 10,
        Landmark = 11
    }

    public enum CollisionMode
    {
        SingleBox = 0,
        CompoundBoxes = 1,
        ExtrudedConvexParts = 2
    }

    public enum PublicSpaceType
    {
        Plaza = 0,
        Park = 1,
        PocketPark = 2,
        ParkingLot = 3,
        ArcadeTerrace = 4,
        CoastalPromenade = 5,
        GreenBuffer = 6,
        SouqAlley = 7
    }

    public enum WaterBodyKind
    {
        OpenSea = 0,
        MarinaBasin = 1,
        PortBasin = 2,
        Fountain = 3
    }

    public enum VegetationSpecies
    {
        DatePalm = 0,
        ElmTree = 1,
        OakTree = 2,
        Shrub = 3
    }

    public enum ParkingKind
    {
        SurfaceLot = 0,
        Garage = 1,
        OnStreetStrip = 2,
        LayBy = 3
    }

    public enum StreamPriority
    {
        HeroCore = 0,
        Primary = 1,
        Secondary = 2,
        DistantSea = 3,
        ExpansionEmpty = 4
    }

    [Serializable]
    public sealed class WorldCoordinatesDto
    {
        public string schemaVersion = "1.1.0";
        public string unit = "meters";
        public string handedness = "unity_left_handed_y_up";
        public Vec2Dto playableMinXZ = new Vec2Dto(-2000f, -2000f);
        public Vec2Dto playableMaxXZ = new Vec2Dto(2000f, 2000f);
        public Vec2Dto gridOriginXZ = new Vec2Dto(-2048f, -2048f);
        public float chunkSizeMeters = 256f;
        public int chunkGridCount = 16;
        public float seaLevelY = 0f;
        public float coastalElevationY = 2.0f;

        public ChunkCoordDto WorldToChunk(float x, float z)
        {
            int cx = (int)Math.Floor((x - gridOriginXZ.x) / chunkSizeMeters);
            int cz = (int)Math.Floor((z - gridOriginXZ.y) / chunkSizeMeters);
            return new ChunkCoordDto(cx, cz);
        }

        public RectXZDto ChunkBounds(int cx, int cz)
        {
            float minX = gridOriginXZ.x + cx * chunkSizeMeters;
            float minZ = gridOriginXZ.y + cz * chunkSizeMeters;
            return new RectXZDto(minX, minZ, minX + chunkSizeMeters, minZ + chunkSizeMeters);
        }

        public bool IsInsidePlayable(float x, float z, float tolerance = 0f)
        {
            return x >= playableMinXZ.x - tolerance && x <= playableMaxXZ.x + tolerance
                && z >= playableMinXZ.y - tolerance && z <= playableMaxXZ.y + tolerance;
        }

        /// <summary>
        /// PlacementPivot = (FootprintCentroid.X, groundY, FootprintCentroid.Z) - RotateY(AssetPivotOffset * Scale, rotYDeg).
        /// </summary>
        public static Vec3Dto ComputePlacementPivot(
            Vec2Dto footprintCentroidXZ,
            float groundY,
            Vec3Dto assetPivotOffsetLocal,
            float scale,
            float rotYDeg)
        {
            Vec3Dto scaled = new Vec3Dto(
                assetPivotOffsetLocal.x * scale,
                assetPivotOffsetLocal.y * scale,
                assetPivotOffsetLocal.z * scale);
            Vec3Dto rotated = CityGeometryMath.RotateY(scaled, rotYDeg);
            return new Vec3Dto(
                footprintCentroidXZ.x - rotated.x,
                groundY - rotated.y,
                footprintCentroidXZ.y - rotated.z);
        }
    }
}
