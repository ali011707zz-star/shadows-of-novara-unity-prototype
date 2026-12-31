using System;

namespace Novara.CityData
{
    [Serializable]
    public sealed class PedestrianNodeDto
    {
        public string id = "";
        public Vec3Dto posXYZ;
        public bool isCrosswalk;
        public string chunkKey = "";
    }

    [Serializable]
    public sealed class PedestrianEdgeDto
    {
        public string id = "";
        public string fromNodeId = "";
        public string toNodeId = "";
        public float widthM = 2.5f;
        public string surfaceType = "sidewalk";
        public bool hasCrosswalk;
        public float rampSlope;
    }

    [Serializable]
    public sealed class PedestrianPathsDto
    {
        public string schemaVersion = "1.1.0";
        public PedestrianNodeDto[] nodes = Array.Empty<PedestrianNodeDto>();
        public PedestrianEdgeDto[] edges = Array.Empty<PedestrianEdgeDto>();
    }

    [Serializable]
    public sealed class TrafficRouteDto
    {
        public string id = "";
        public string roadSegmentId = "";
        public int laneIndex;
        public int direction = 1;
        public Vec3Dto[] waypoints = Array.Empty<Vec3Dto>();
        public int speedLimitKmh = 50;
        public string[] nextRouteIds = Array.Empty<string>();
        public string stopAtIntersectionId = "";
    }

    [Serializable]
    public sealed class TrafficRoutesDto
    {
        public string schemaVersion = "1.1.0";
        public TrafficRouteDto[] routes = Array.Empty<TrafficRouteDto>();
    }
}
