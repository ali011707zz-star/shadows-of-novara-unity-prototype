using System;

namespace Novara.CityData
{
    [Serializable]
    public sealed class DistrictDto
    {
        public string id = "";
        public string displayNameAr = "";
        public string displayNameEn = "";
        public int kind;
        public Vec2Dto[] boundsPolygonXZ = Array.Empty<Vec2Dto>();
        public RectXZDto boundingRectXZ;
        public float targetElevationY = 2.5f;
        public float minHeightM;
        public float maxHeightM;
        public float maxFar;
        public float minOpenSpaceRatio;
        public string profileId = "";
    }

    [Serializable]
    public sealed class RoadProfileDto
    {
        public string profileId = "";
        public int roadClass;
        public int lanesForward;
        public int lanesBackward;
        public float laneWidthM;
        public float medianWidthM;
        public float shoulderLeftM;
        public float shoulderRightM;
        public float parkingLeftM;
        public float parkingRightM;
        public float cyclePathWidthM;
        public int cycleSide;
        public float sidewalkLeftM;
        public float sidewalkRightM;
        public float bufferTotalM;
        public float curbHeightM = 0.15f;
        public int speedLimitKmh;
        public float declaredRowWidthM;

        public float ComputeRowWidth()
        {
            float roadway = (lanesForward + lanesBackward) * laneWidthM;
            return roadway + medianWidthM + shoulderLeftM + shoulderRightM
                + parkingLeftM + parkingRightM + cyclePathWidthM
                + sidewalkLeftM + sidewalkRightM + bufferTotalM;
        }

        public float ComputeCarriagewayWidth()
        {
            return (lanesForward + lanesBackward) * laneWidthM
                + medianWidthM + shoulderLeftM + shoulderRightM;
        }
    }

    [Serializable]
    public sealed class RoadSegmentDto
    {
        public string id = "";
        public int roadClass;
        public string profileId = "";
        public string fromIntersectionId = "";
        public string toIntersectionId = "";
        public Vec3Dto[] controlPoints = Array.Empty<Vec3Dto>();
        public float derivedRowWidthM;
        public float arcLengthStartM;
        public int speedLimitKmh;
        public string markingsPresetId = "";
        public float streetLightSpacingM;
        public bool isPlannedMarinePier;
        public ChunkCoordDto[] chunkKeys = Array.Empty<ChunkCoordDto>();
    }

    [Serializable]
    public sealed class IntersectionDto
    {
        public string id = "";
        public Vec3Dto centerXYZ;
        public int type;
        public int controlType;
        public float outerRadiusM = 6f;
        public float clearanceEnvelopeM = 6f;
        public bool isPlannedBoundaryExit;
        public bool isCulDeSac;
        public string[] connectedRoadIds = Array.Empty<string>();
        public string[] crosswalkRoadIds = Array.Empty<string>();
    }

    [Serializable]
    public sealed class RoundaboutDto
    {
        public string id = "";
        public string intersectionId = "";
        public Vec3Dto centerXYZ;
        public float outerRadiusM = 16f;
        public float innerIslandRadiusM = 7.5f;
        public float apronWidthM = 1.5f;
        public string[] entryRoadIds = Array.Empty<string>();
    }

    [Serializable]
    public sealed class ParcelDto
    {
        public string id = "";
        public string districtId = "";
        public string blockId = "";
        public int role;
        public Vec2Dto[] polygonXZ = Array.Empty<Vec2Dto>();
        public string frontageRoadId = "";
        public float setbackMeters;
        public Vec2Dto[] entryPointsXZ = Array.Empty<Vec2Dto>();
    }

    [Serializable]
    public sealed class BuildingFootprintDto
    {
        public string id = "";
        public Vec2Dto[] polygonXZ = Array.Empty<Vec2Dto>();
        public Vec2Dto centroidXZ;
        public RectXZDto boundingRectXZ;
        public bool isConcave;
        public bool isPartyWall;
        public float obbToAreaRatio = 1f;
    }

    [Serializable]
    public sealed class BuildingDto
    {
        public string id = "";
        public string parcelId = "";
        public int category;
        public string footprintId = "";
        public string primaryChunkKey = "";
        public float heightM;
        public float podiumHeightM;
        public int floors;
        public float rotYDeg;
        public string modularKitId = "";
        public int variantSeed;
        public int collisionMode;
        public RectXZDto[] collisionBounds = Array.Empty<RectXZDto>();
        public Vec3Dto assetPivotOffsetXYZ;
        public bool isEnterable;
        public bool isMarineStructure;
        public int maxAllowedMaterials = 6;
    }

    [Serializable]
    public sealed class LandmarkDto
    {
        public string id = "";
        public string displayNameAr = "";
        public string displayNameEn = "";
        public string districtId = "";
        public string parcelId = "";
        public string footprintId = "";
        public string primaryChunkKey = "";
        public Vec2Dto footprintCentroidXZ;
        public float groundY = 2.5f;
        public Vec3Dto assetPivotOffsetXYZ;
        public float rotYDeg;
        public float heightM;
        public string prefabKey = "";
        public string hlod3SilhouetteKey = "";
        public bool isMarineStructure;
    }

    [Serializable]
    public sealed class AnchorPointDto
    {
        public string tag = "";
        public Vec3Dto posXYZ;
        public float rotYDeg;
    }

    [Serializable]
    public sealed class PublicSpaceDto
    {
        public string id = "";
        public string districtId = "";
        public string parcelId = "";
        public int spaceType;
        public Vec2Dto[] polygonXZ = Array.Empty<Vec2Dto>();
        public float surfaceElevationY = 2.65f;
        public float minWalkwayClearanceM = 2.2f;
        public AnchorPointDto[] anchorPoints = Array.Empty<AnchorPointDto>();
    }

    [Serializable]
    public sealed class WaterfrontDto
    {
        public string id = "wf_main";
        public Vec2Dto[] coastlinePolylineXZ = Array.Empty<Vec2Dto>();
        public float seawallSetbackM = 12.0f;
        public string[] coastalDistrictIds = Array.Empty<string>();
        public string[] marineStructureIds = Array.Empty<string>();
    }

    [Serializable]
    public sealed class WaterBodyDto
    {
        public string id = "";
        public int kind;
        public Vec2Dto[] polygonXZ = Array.Empty<Vec2Dto>();
        public float waterSurfaceY;
        public float bedDepthM = 4.0f;
        public bool isPlayable;
        public bool isNavigableBoat;
    }

    [Serializable]
    public sealed class VegetationItemDto
    {
        public string id = "";
        public string districtId = "";
        public int species;
        public Vec3Dto posXYZ;
        public float rotYDeg;
        public float scale = 1f;
        public string instancingGroupId = "";
        public string chunkKey = "";
    }

    [Serializable]
    public sealed class ParkingAreaDto
    {
        public string id = "";
        public int kind;
        public Vec2Dto[] polygonXZ = Array.Empty<Vec2Dto>();
        public int stallCount;
        public float stallWidthM = 2.5f;
        public float stallLengthM = 5.0f;
        public string accessRoadId = "";
        public string anchorSpawnTag = "";
    }

    [Serializable]
    public sealed class ClippedRoadSliceDto
    {
        public string roadSegmentId = "";
        public Vec2Dto startPointXZ;
        public Vec2Dto endPointXZ;
        public float arcStartM;
        public float arcEndM;
    }

    [Serializable]
    public sealed class ChunkIndexEntryDto
    {
        public int cx;
        public int cz;
        public string chunkKey = "";
        public string filePath = "";
        public int streamPriority;
        public string hlodProxyKey = "";
        public string dataHashSha256 = "";
    }

    [Serializable]
    public sealed class CityChunkDto
    {
        public string schemaVersion = "1.1.0";
        public int cx;
        public int cz;
        public string chunkKey = "";
        public RectXZDto boundsXZ;
        public string[] districtIds = Array.Empty<string>();
        public ClippedRoadSliceDto[] clippedRoadSlices = Array.Empty<ClippedRoadSliceDto>();
        public IntersectionDto[] intersections = Array.Empty<IntersectionDto>();
        public RoundaboutDto[] roundabouts = Array.Empty<RoundaboutDto>();
        public ParcelDto[] parcels = Array.Empty<ParcelDto>();
        public BuildingFootprintDto[] buildingFootprints = Array.Empty<BuildingFootprintDto>();
        public BuildingDto[] buildings = Array.Empty<BuildingDto>();
        public PublicSpaceDto[] publicSpaces = Array.Empty<PublicSpaceDto>();
        public ParkingAreaDto[] parkingAreas = Array.Empty<ParkingAreaDto>();
        public VegetationItemDto[] vegetation = Array.Empty<VegetationItemDto>();
        public int streamPriority;
        public string[] hlodProxyKeys = Array.Empty<string>();
    }

    [Serializable]
    public sealed class CityManifestDto
    {
        public string schemaVersion = "1.1.0";
        public WorldCoordinatesDto world = new WorldCoordinatesDto();
        public DistrictDto[] districts = Array.Empty<DistrictDto>();
        public RoadProfileDto[] roadProfiles = Array.Empty<RoadProfileDto>();
        public RoadSegmentDto[] roadSegments = Array.Empty<RoadSegmentDto>();
        public IntersectionDto[] intersections = Array.Empty<IntersectionDto>();
        public RoundaboutDto[] roundabouts = Array.Empty<RoundaboutDto>();
        public WaterfrontDto waterfront = new WaterfrontDto();
        public WaterBodyDto[] waterBodies = Array.Empty<WaterBodyDto>();
        public LandmarkDto[] landmarks = Array.Empty<LandmarkDto>();
        public BuildingFootprintDto[] landmarkFootprints = Array.Empty<BuildingFootprintDto>();
        public ChunkIndexEntryDto[] chunkIndex = Array.Empty<ChunkIndexEntryDto>();
    }
}
