using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Novara.CityCore.Generation;
using Novara.CityData;
using Novara.CityValidator;
using Novara.Core;
using Novara.Simulation;
using Novara.Vehicles;

namespace Novara.City
{
    public sealed class NovaraCitySliceBuilder : MonoBehaviour
    {
        [Serializable]
        public sealed class KitPrefabEntry
        {
            public string kitId = "";
            public GameObject prefab;
        }

        [Header("Canonical Novara.CityCore JSON Data (v1.1.0)")]
        [SerializeField] private TextAsset manifestJson;
        [SerializeField] private TextAsset[] chunkJsons;
        [SerializeField] private TextAsset pedestrianPathsJson;
        [SerializeField] private TextAsset trafficRoutesJson;

        [Header("PBR & Procedural Facade Textures")]
        [SerializeField] private Texture2D asphaltAlbedo;
        [SerializeField] private Texture2D asphaltNormal;
        [SerializeField] private Texture2D pavingAlbedo;
        [SerializeField] private Texture2D pavingNormal;
        [SerializeField] private Texture2D groundAlbedo;
        [SerializeField] private Texture2D plazaAlbedo;
        [SerializeField] private Texture2D grassAlbedo;
        [SerializeField] private Texture2D glassFacadeAlbedo;
        [SerializeField] private Texture2D glassFacadeEmission;
        [SerializeField] private Texture2D residentialFacadeAlbedo;
        [SerializeField] private Texture2D residentialFacadeEmission;
        [SerializeField] private Texture2D villaFacadeAlbedo;
        [SerializeField] private Texture2D villaFacadeEmission;
        [SerializeField] private Texture2D shopfrontAlbedo;
        [SerializeField] private Texture2D shopfrontEmission;
        [SerializeField] private Texture2D parkingFacadeAlbedo;
        [SerializeField] private Texture2D parkingFacadeEmission;
        [SerializeField] private Texture2D skylineAlbedo;
        [SerializeField] private Texture2D skylineEmission;
        [SerializeField] private Texture2D contactShadowTex;

        [Header("Modular Kits, Props & Parked Vehicles")]
        [SerializeField] private List<KitPrefabEntry> modularPrefabs = new List<KitPrefabEntry>();
        [SerializeField] private List<CityDistrictManager.PropPrefabEntry> propPrefabs = new List<CityDistrictManager.PropPrefabEntry>();
        [SerializeField] private GameObject[] parkedCarPrefabs;

        [SerializeField] private List<Vector2> _trafficLoopWaypoints = new List<Vector2>();
        [SerializeField] private List<Transform> _streetLampPositions = new List<Transform>();
        [SerializeField] private List<Material> _nightWindowMaterials = new List<Material>();
        [SerializeField] private List<Material> _lampBulbMaterials = new List<Material>();

        private readonly Dictionary<string, GameObject> _chunkRoots = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private CityManifestDto _manifest;
        private PedestrianPathsDto _pedPaths;
        private TrafficRoutesDto _trafficRoutes;

        public CityManifestDto Manifest => EnsureLoadedManifest();
        public PedestrianPathsDto PedestrianPaths => _pedPaths;
        public TrafficRoutesDto TrafficRoutes => _trafficRoutes;
        public IReadOnlyList<Vector2> TrafficLoopWaypoints => _trafficLoopWaypoints;
        public IReadOnlyList<Transform> StreetLampPositions => _streetLampPositions;
        public IReadOnlyList<Material> NightWindowMaterials => _nightWindowMaterials;
        public IReadOnlyList<Material> LampBulbMaterials => _lampBulbMaterials;
        public Texture2D ContactShadowTexture => contactShadowTex;

        public Vector3 PlayerSpawnWorld => new Vector3(-43.0f, 2.68f, 16.0f);
        public float PlayerSpawnYawDeg => 12f; // Face North toward Hero Car Lay-by & Novara Spire
        public Vector3 HeroVehicleSpawnWorld => new Vector3(-28.0f, 2.56f, 90.0f);
        public float HeroVehicleYawDeg => 90f; // Face East down Grand Central Blvd

        public void SetJsonAssets(TextAsset manifest, TextAsset[] chunks, TextAsset pedPaths, TextAsset trafficRoutes)
        {
            manifestJson = manifest;
            chunkJsons = chunks;
            pedestrianPathsJson = pedPaths;
            trafficRoutesJson = trafficRoutes;
        }

        public void SetTextures(
            Texture2D aspAlbedo, Texture2D aspNormal,
            Texture2D pavAlbedo, Texture2D pavNormal,
            Texture2D gndAlbedo, Texture2D plzAlbedo, Texture2D grsAlbedo)
        {
            asphaltAlbedo = aspAlbedo;
            asphaltNormal = aspNormal;
            pavingAlbedo = pavAlbedo;
            pavingNormal = pavNormal;
            groundAlbedo = gndAlbedo;
            plazaAlbedo = plzAlbedo;
            grassAlbedo = grsAlbedo;
        }

        public void SetProceduralTextures(
            Texture2D glassAlb, Texture2D glassEm,
            Texture2D resAlb, Texture2D resEm,
            Texture2D vilAlb, Texture2D vilEm,
            Texture2D shopAlb, Texture2D shopEm,
            Texture2D parkAlb, Texture2D parkEm,
            Texture2D skyAlb, Texture2D skyEm,
            Texture2D shadowTex)
        {
            glassFacadeAlbedo = glassAlb;
            glassFacadeEmission = glassEm;
            residentialFacadeAlbedo = resAlb;
            residentialFacadeEmission = resEm;
            villaFacadeAlbedo = vilAlb;
            villaFacadeEmission = vilEm;
            shopfrontAlbedo = shopAlb;
            shopfrontEmission = shopEm;
            parkingFacadeAlbedo = parkAlb;
            parkingFacadeEmission = parkEm;
            skylineAlbedo = skyAlb;
            skylineEmission = skyEm;
            contactShadowTex = shadowTex;
        }

        public void SetPrefabs(
            List<KitPrefabEntry> kits,
            List<CityDistrictManager.PropPrefabEntry> props,
            GameObject[] staticParkedCars = null)
        {
            modularPrefabs = kits ?? new List<KitPrefabEntry>();
            propPrefabs = props ?? new List<CityDistrictManager.PropPrefabEntry>();
            parkedCarPrefabs = staticParkedCars;
        }

        private CityManifestDto EnsureLoadedManifest()
        {
            if (_manifest == null && manifestJson != null && !string.IsNullOrEmpty(manifestJson.text))
                _manifest = JsonUtility.FromJson<CityManifestDto>(manifestJson.text);
            return _manifest;
        }

        public void GenerateSlice500m(Dictionary<Material, Material> materialCache = null)
        {
            ClearChildren();
            var sharedCache = materialCache ?? new Dictionary<Material, Material>();
            if (manifestJson == null)
            {
                Debug.LogError("[NovaraCitySliceBuilder] Missing manifestJson reference.");
                return;
            }

            _manifest = JsonUtility.FromJson<CityManifestDto>(manifestJson.text);
            var chunks = new List<CityChunkDto>();
            if (chunkJsons != null)
            {
                for (int i = 0; i < chunkJsons.Length; i++)
                {
                    if (chunkJsons[i] == null || string.IsNullOrEmpty(chunkJsons[i].text)) continue;
                    var dto = JsonUtility.FromJson<CityChunkDto>(chunkJsons[i].text);
                    if (dto != null) chunks.Add(dto);
                }
            }
            if (pedestrianPathsJson != null && !string.IsNullOrEmpty(pedestrianPathsJson.text))
                _pedPaths = JsonUtility.FromJson<PedestrianPathsDto>(pedestrianPathsJson.text);
            if (trafficRoutesJson != null && !string.IsNullOrEmpty(trafficRoutesJson.text))
                _trafficRoutes = JsonUtility.FromJson<TrafficRoutesDto>(trafficRoutesJson.text);

            var chunkArr = chunks.ToArray();
            ValidationReport report = CityValidatorRunner.ValidateAll(_manifest, chunkArr, _pedPaths, "Unity_Slice500m");
            if (!report.Passed)
                Debug.LogError($"[NovaraCitySliceBuilder] CityValidator FAILED with {report.ErrorCount} errors.");
            else
                Debug.Log($"[NovaraCitySliceBuilder] CityValidator PASSED (0 errors, {report.WarningCount} warnings).");

            int roadLayer = LayerOrDefault("Road");
            int swLayer = LayerOrDefault("Sidewalk");
            int gndLayer = LayerOrDefault("Ground");
            int bldgLayer = LayerOrDefault("Building");

            // Shared URP/Lit materials (massive Draw Call savings on Android Mali-G57 MC2!)
            var matAsphalt = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_Asphalt",
                asphaltAlbedo != null ? new Color(0.86f, 0.87f, 0.90f) : new Color(0.28f, 0.29f, 0.32f),
                0.20f, 0f, asphaltAlbedo, asphaltNormal, Vector2.one);
            var matSidewalk = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_Sidewalk",
                pavingAlbedo != null ? new Color(0.95f, 0.93f, 0.89f) : new Color(0.76f, 0.72f, 0.65f),
                0.18f, 0f, pavingAlbedo, pavingNormal, Vector2.one);
            var matMedian = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_Median",
                grassAlbedo != null ? new Color(0.76f, 0.88f, 0.70f) : new Color(0.30f, 0.48f, 0.26f),
                0.10f, 0f, grassAlbedo, null, Vector2.one);
            var matCycle = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_CyclePath", new Color(0.11f, 0.49f, 0.47f), 0.24f, 0f);
            var matSouq = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_SouqPaving",
                plazaAlbedo != null ? new Color(0.96f, 0.90f, 0.78f) : new Color(0.84f, 0.75f, 0.60f),
                0.22f, 0f, plazaAlbedo, null, Vector2.one);
            var matApron = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_ParcelApron",
                plazaAlbedo != null ? new Color(0.88f, 0.85f, 0.79f) : new Color(0.76f, 0.72f, 0.65f),
                0.16f, 0f, plazaAlbedo, pavingNormal, Vector2.one);
            var matMarkings = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_Markings", new Color(0.96f, 0.95f, 0.90f), 0.10f, 0f);
            var matWall = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_CourtyardWall", new Color(0.84f, 0.79f, 0.70f), 0.18f, 0f);
            var matBarrier = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_RoadBarrier", new Color(0.78f, 0.56f, 0.24f), 0.18f, 0f);
            var matSkyline = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_HLOD3_Skyline",
                skylineAlbedo != null ? Color.white : new Color(0.64f, 0.70f, 0.78f),
                0.22f, 0.12f, skylineAlbedo, null, Vector2.one, skylineEmission);
            var matGround = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_DesertApron",
                groundAlbedo != null ? new Color(0.50f, 0.45f, 0.37f) : new Color(0.58f, 0.52f, 0.44f),
                0.06f, 0f, groundAlbedo, null, new Vector2(128f, 128f));
            var matUrbanDeck = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_UrbanDeck",
                plazaAlbedo != null ? new Color(0.62f, 0.60f, 0.56f) : new Color(0.58f, 0.56f, 0.52f),
                0.14f, 0f, plazaAlbedo, pavingNormal, new Vector2(80f, 80f));
            var matPlaza = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_Plaza",
                plazaAlbedo != null ? new Color(0.76f, 0.74f, 0.69f) : new Color(0.72f, 0.69f, 0.63f),
                0.20f, 0f, plazaAlbedo, pavingNormal, Vector2.one);

            // Crisp batched architectural facade materials (real-world meter UVs!)
            var matModGlass = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Mod_GlassTower",
                glassFacadeAlbedo != null ? Color.white : new Color(0.24f, 0.44f, 0.62f),
                0.78f, 0.30f, glassFacadeAlbedo, null, Vector2.one, glassFacadeEmission);
            var matModRes = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Mod_Residential",
                residentialFacadeAlbedo != null ? Color.white : new Color(0.85f, 0.78f, 0.66f),
                0.22f, 0.04f, residentialFacadeAlbedo, null, Vector2.one, residentialFacadeEmission);
            var matModVilla = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Mod_VillaStucco",
                villaFacadeAlbedo != null ? Color.white : new Color(0.92f, 0.88f, 0.80f),
                0.18f, 0.02f, villaFacadeAlbedo, null, Vector2.one, villaFacadeEmission);
            var matModShop = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Mod_Shopfront",
                shopfrontAlbedo != null ? Color.white : new Color(0.84f, 0.78f, 0.68f),
                0.38f, 0.08f, shopfrontAlbedo, null, Vector2.one, shopfrontEmission);
            var matModPark = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Mod_ParkingDeck",
                parkingFacadeAlbedo != null ? Color.white : new Color(0.66f, 0.65f, 0.62f),
                0.16f, 0.06f, parkingFacadeAlbedo, null, Vector2.one, parkingFacadeEmission);
            var matStoneTrim = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Mod_StoneTrim", new Color(0.76f, 0.72f, 0.64f), 0.22f, 0.04f);
            var matRoofDark = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Mod_RoofDark", new Color(0.30f, 0.32f, 0.35f), 0.16f, 0.18f);
            var matBeacon = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_Beacon", new Color(0.98f, 0.86f, 0.60f), 0.6f, 0f);
            var matBulb = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_LampBulb", new Color(1.0f, 0.90f, 0.66f), 0.4f, 0f);

            // Register night-emissive facade materials cleanly (LightingManager drives intensity)
            _nightWindowMaterials.Add(matModGlass);
            _nightWindowMaterials.Add(matModRes);
            _nightWindowMaterials.Add(matModVilla);
            _nightWindowMaterials.Add(matModShop);
            _nightWindowMaterials.Add(matModPark);
            _nightWindowMaterials.Add(matSkyline);
            _nightWindowMaterials.Add(matBeacon);
            _lampBulbMaterials.Add(matBulb);

            // 1. Vast muted desert ground apron (1800x1800m, zero world cliff) + continuous urban stone deck inside the 500x500m city (Y=2.48 < RoadY=2.50!)
            BuildFlatBox("Slice_GroundApron", transform, new Vector3(150f, 2.39f, 150f), new Vector3(1800f, 0.10f, 1800f), matGround, gndLayer, true);
            BuildFlatBox("Slice_UrbanDeck", transform, new Vector3(150f, 2.43f, 150f), new Vector3(500f, 0.10f, 500f), matUrbanDeck, swLayer, true);

            // 2. Pure-C# roads, tight intersections, corner sidewalks, roundabout, parcel aprons, villa walls, barriers, HLOD3 skyline
            CitySliceMeshBundle bundle = CityRoadMeshBuilder.Build(_manifest, chunkArr);
            BuildCoreMeshObject("Slice_Asphalt", transform, bundle.Asphalt, matAsphalt, roadLayer, true, false);
            BuildCoreMeshObject("Slice_Sidewalks", transform, bundle.Sidewalks, matSidewalk, swLayer, true, false);
            BuildCoreMeshObject("Slice_Medians", transform, bundle.Medians, matMedian, swLayer, true, false);
            BuildCoreMeshObject("Slice_CyclePath", transform, bundle.CyclePath, matCycle, swLayer, true, false);
            BuildCoreMeshObject("Slice_SouqPaving", transform, bundle.SouqPaving, matSouq, swLayer, true, false);
            BuildCoreMeshObject("Slice_ParcelAprons", transform, bundle.ParcelAprons, matApron, swLayer, true, false);
            BuildCoreMeshObject("Slice_Markings", transform, bundle.Markings, matMarkings, 0, false, false);
            BuildCoreMeshObject("Slice_BoundaryWalls", transform, bundle.BoundaryWalls, matWall, bldgLayer, true, true);
            BuildCoreMeshObject("Slice_RoadBarriers", transform, bundle.RoadBarriers, matBarrier, bldgLayer, true, false);
            BuildCoreMeshObject("Slice_HLOD3_DistantSkyline", transform, bundle.DistantSkyline, matSkyline, 0, false, false);

            _trafficLoopWaypoints.Clear();
            foreach (var wp in bundle.TrafficLoopWaypoints)
                _trafficLoopWaypoints.Add(new Vector2(wp.x, wp.y));

            // 3. Build 3x3 chunk hierarchy with BATCHED procedural modular architecture (<= 7 Draw Calls per chunk!)
            for (int i = 0; i < chunkArr.Length; i++)
            {
                CityChunkDto chk = chunkArr[i];
                var chkGo = new GameObject($"Chunk_{chk.chunkKey}");
                chkGo.transform.SetParent(transform, false);
                _chunkRoots[chk.chunkKey] = chkGo;

                BuildChunkPublicSpaces(chk, chkGo.transform, matPlaza, matMedian, swLayer, sharedCache);
                BuildChunkBuildings(chk, chkGo.transform, bldgLayer,
                    matModGlass, matModRes, matModVilla, matModShop, matModPark, matStoneTrim, matRoofDark, matBeacon, sharedCache);
                BuildChunkVegetation(chk, chkGo.transform, sharedCache);
            }

            // 4. Build Hero Landmark: Novara Spire (260m) with retail/lobby podium at exact (+69, 2.5, +298)
            BuildLandmarks(transform, bldgLayer, matModShop, matModGlass, matStoneTrim, matRoofDark, matBeacon, sharedCache);

            // 5. Build Street Lamps, Bus Shelters, Signals, Roundabout Palms & Parked Static Vehicles
            BuildStreetLamps(bundle.StreetLampPositions, sharedCache);
            BuildIntersectionSignalsAndRoundabout(sharedCache);
            BuildStreetFurnitureAndParkedCars(sharedCache, bldgLayer);

            // 6. Dress the hero street (Grand Central Blvd) so the street the player spawns on reads as a
            //    finished place: lamps, palms, benches, planters, bollards, bins, hydrants, a bus shelter.
            DressShowcaseStreet(sharedCache);
        }

        public void UpdateChunkStreaming(Vector3 focusWorldPos, float activeRadiusMeters = 650f)
        {
            if (_manifest == null || _manifest.world == null) return;
            foreach (var kv in _chunkRoots)
            {
                if (kv.Value == null) continue;
                string[] parts = kv.Key.Split('_');
                if (parts.Length != 3) continue;
                if (!int.TryParse(parts[1], out int cx) || !int.TryParse(parts[2], out int cz)) continue;
                RectXZDto b = _manifest.world.ChunkBounds(cx, cz);
                float dx = focusWorldPos.x - b.Center.x;
                float dz = focusWorldPos.z - b.Center.y;
                bool visible = (dx * dx + dz * dz) <= activeRadiusMeters * activeRadiusMeters;
                if (kv.Value.activeSelf != visible) kv.Value.SetActive(visible);
            }
        }

        private void BuildChunkPublicSpaces(
            CityChunkDto chk, Transform parent, Material matPlaza, Material matGrass, int swLayer,
            Dictionary<Material, Material> sharedCache)
        {
            if (chk.publicSpaces == null) return;
            foreach (var ps in chk.publicSpaces)
            {
                RectXZDto br = CityGeometryMath.BoundingRect(ps.polygonXZ);
                float topY = ps.surfaceElevationY;
                bool isPark = ps.spaceType == (int)PublicSpaceType.PocketPark || ps.spaceType == (int)PublicSpaceType.Park;

                // Proper world-space meter UV slab (1 tile / 4m grass or 3.5m plaza!) — zero blurry blotches!
                var surfaceMesh = new CoreMeshData();
                float tileM = isPark ? 4.0f : 3.5f;
                surfaceMesh.AddQuad(
                    new Vec3Dto(br.minX, topY, br.minZ), new Vec3Dto(br.minX, topY, br.maxZ),
                    new Vec3Dto(br.maxX, topY, br.maxZ), new Vec3Dto(br.maxX, topY, br.minZ),
                    new Vec3Dto(0f, 1f, 0f),
                    new Vec2Dto(br.minX / tileM, br.minZ / tileM),
                    new Vec2Dto(br.minX / tileM, br.maxZ / tileM),
                    new Vec2Dto(br.maxX / tileM, br.maxZ / tileM),
                    new Vec2Dto(br.maxX / tileM, br.minZ / tileM));
                BuildCoreMeshObject(ps.id, parent, surfaceMesh, isPark ? matGrass : matPlaza, swLayer, true, false);

                if (ps.id == "ps_civic_fountain_plaza")
                {
                    SpawnProp(PropKind.Fountain, parent, new Vector3(-43f, topY, 44f), 0f, 2.5f, sharedCache);
                    SpawnProp(PropKind.BenchModern, parent, new Vector3(-43f, topY, 37.2f), 0f, 0.65f, sharedCache);
                    SpawnProp(PropKind.BenchModern, parent, new Vector3(-43f, topY, 50.8f), 180f, 0.65f, sharedCache);
                    SpawnProp(PropKind.BenchModern, parent, new Vector3(-36.2f, topY, 44f), 270f, 0.65f, sharedCache);
                    SpawnProp(PropKind.BenchModern, parent, new Vector3(-49.8f, topY, 44f), 90f, 0.65f, sharedCache);
                    SpawnProp(PropKind.LampClassic, parent, new Vector3(-28f, topY, 72f), 0f, 4.2f, sharedCache, true);
                    SpawnProp(PropKind.LampClassic, parent, new Vector3(-58f, topY, 72f), 0f, 4.2f, sharedCache, true);
                    SpawnProp(PropKind.LampClassic, parent, new Vector3(-28f, topY, 22f), 0f, 4.2f, sharedCache);
                    SpawnProp(PropKind.LampClassic, parent, new Vector3(-58f, topY, 22f), 0f, 4.2f, sharedCache);
                    SpawnProp(PropKind.PlanterBox, parent, new Vector3(-34f, topY, 24f), 0f, 0.9f, sharedCache);
                    SpawnProp(PropKind.PlanterBox, parent, new Vector3(-52f, topY, 24f), 0f, 0.9f, sharedCache);
                    SpawnProp(PropKind.TrashBin, parent, new Vector3(-34f, topY, 38f), 0f, 0.95f, sharedCache);
                    // Bollards lining north street edge
                    for (float bx = -58f; bx <= -28f; bx += 6f)
                        SpawnProp(PropKind.Bollard, parent, new Vector3(bx, topY, 76.5f), 0f, 0.85f, sharedCache);
                }
                else if (ps.id == "ps_al_nakheel_pocket_park")
                {
                    // Paved cross-walkways + central circular plaza inside Al-Nakheel Pocket Park!
                    float cx = br.Center.x;
                    float cz = br.Center.y;
                    var pathMesh = new CoreMeshData();
                    float pathY = topY + 0.025f;
                    pathMesh.AddQuad(
                        new Vec3Dto(cx - 2.6f, pathY, br.minZ), new Vec3Dto(cx - 2.6f, pathY, br.maxZ),
                        new Vec3Dto(cx + 2.6f, pathY, br.maxZ), new Vec3Dto(cx + 2.6f, pathY, br.minZ),
                        new Vec3Dto(0f, 1f, 0f),
                        new Vec2Dto(0f, br.minZ / 3.5f), new Vec2Dto(0f, br.maxZ / 3.5f),
                        new Vec2Dto(5.2f / 3.5f, br.maxZ / 3.5f), new Vec2Dto(5.2f / 3.5f, br.minZ / 3.5f));
                    pathMesh.AddQuad(
                        new Vec3Dto(br.minX, pathY, cz - 2.6f), new Vec3Dto(br.minX, pathY, cz + 2.6f),
                        new Vec3Dto(br.maxX, pathY, cz + 2.6f), new Vec3Dto(br.maxX, pathY, cz - 2.6f),
                        new Vec3Dto(0f, 1f, 0f),
                        new Vec2Dto(br.minX / 3.5f, 0f), new Vec2Dto(br.minX / 3.5f, 5.2f / 3.5f),
                        new Vec2Dto(br.maxX / 3.5f, 5.2f / 3.5f), new Vec2Dto(br.maxX / 3.5f, 0f));
                    pathMesh.AddQuad(
                        new Vec3Dto(cx - 9f, pathY + 0.005f, cz - 9f), new Vec3Dto(cx - 9f, pathY + 0.005f, cz + 9f),
                        new Vec3Dto(cx + 9f, pathY + 0.005f, cz + 9f), new Vec3Dto(cx + 9f, pathY + 0.005f, cz - 9f),
                        new Vec3Dto(0f, 1f, 0f),
                        new Vec2Dto(0f, 0f), new Vec2Dto(0f, 5.1f), new Vec2Dto(5.1f, 5.1f), new Vec2Dto(5.1f, 0f));
                    BuildCoreMeshObject("Park_Walkways", parent, pathMesh, matPlaza, swLayer, false, false);

                    SpawnProp(PropKind.Fountain, parent, new Vector3(cx, pathY, cz), 0f, 2.2f, sharedCache);
                    SpawnProp(PropKind.BenchPark, parent, new Vector3(cx - 6.8f, pathY, cz), 90f, 0.85f, sharedCache);
                    SpawnProp(PropKind.BenchPark, parent, new Vector3(cx + 6.8f, pathY, cz), 270f, 0.85f, sharedCache);
                    SpawnProp(PropKind.BenchPark, parent, new Vector3(cx, pathY, cz - 6.8f), 0f, 0.85f, sharedCache);
                    SpawnProp(PropKind.BenchPark, parent, new Vector3(cx, pathY, cz + 6.8f), 180f, 0.85f, sharedCache);
                    SpawnProp(PropKind.LampClassic, parent, new Vector3(cx - 8f, pathY, cz - 8f), 0f, 4.2f, sharedCache, true);
                    SpawnProp(PropKind.LampClassic, parent, new Vector3(cx + 8f, pathY, cz + 8f), 0f, 4.2f, sharedCache);
                    SpawnProp(PropKind.TrashBin, parent, new Vector3(cx + 4.5f, pathY, cz - 4.5f), 0f, 0.95f, sharedCache);
                    // Lush palm oasis framing all 4 quadrants of the park
                    float[] px = { br.minX + 12f, br.maxX - 12f, br.minX + 14f, br.maxX - 14f, cx - 16f, cx + 16f };
                    float[] pz = { br.minZ + 14f, br.minZ + 16f, br.maxZ - 14f, br.maxZ - 16f, cz - 28f, cz + 28f };
                    for (int k = 0; k < px.Length; k++)
                        SpawnProp(PropKind.DatePalm, parent, new Vector3(px[k], topY, pz[k]), k * 53f, 8.8f + (k % 3) * 1.1f, sharedCache);
                }
            }
        }

        private void BuildChunkBuildings(
            CityChunkDto chk, Transform parent, int bldgLayer,
            Material matGlass, Material matRes, Material matVilla, Material matShop,
            Material matPark, Material matStone, Material matRoof, Material matBeacon,
            Dictionary<Material, Material> sharedCache)
        {
            if (chk.buildings == null || chk.buildingFootprints == null) return;
            var fpMap = new Dictionary<string, BuildingFootprintDto>(StringComparer.Ordinal);
            foreach (var fp in chk.buildingFootprints) fpMap[fp.id] = fp;

            // Batch ALL procedural modular buildings in this chunk by material (only ~7 Draw Calls per chunk!)
            var mGlass = new CoreMeshData();
            var mRes = new CoreMeshData();
            var mVilla = new CoreMeshData();
            var mShop = new CoreMeshData();
            var mPark = new CoreMeshData();
            var mStone = new CoreMeshData();
            var mRoof = new CoreMeshData();
            var mBeacon = new CoreMeshData();

            const float baseY = 2.50f;
            for (int bIdx = 0; bIdx < chk.buildings.Length; bIdx++)
            {
                BuildingDto b = chk.buildings[bIdx];
                if (!fpMap.TryGetValue(b.footprintId, out var fp)) continue;
                RectXZDto br = fp.boundingRectXZ;
                float cx = fp.centroidXZ.x;
                float cz = fp.centroidXZ.y;
                float w = br.Width * 0.90f;
                float d = br.Depth * 0.90f;
                float h = b.heightM;

                // Deterministic per-building variety: height, facade family and rooftop clutter.
                // Landmark / hand-tuned buildings keep their authored proportions.
                BuildingVariant variant = BuildingVarietyPlan.For(b.variantSeed, bIdx);
                if (b.category == (int)BuildingCategory.Apartment) h *= variant.HeightScale;
                CoreMeshData facadeMesh = variant.FacadeClass == 0 ? mGlass
                    : variant.FacadeClass == 1 ? mRes
                    : variant.FacadeClass == 2 ? mVilla : mShop;

                // Dedicated collider holder matching the exact parcel footprint
                var colGo = new GameObject($"Col_{b.id}");
                colGo.transform.SetParent(parent, false);
                colGo.layer = bldgLayer;
                colGo.isStatic = true;

                // 1. L-shaped concave Café with CompoundBoxes colliders & pergola canopy
                if (b.collisionMode == (int)CollisionMode.CompoundBoxes && b.collisionBounds != null && b.collisionBounds.Length > 0)
                {
                    foreach (var cb in b.collisionBounds)
                    {
                        float wingH = Mathf.Min(h, 5.4f);
                        AddFacadeBox(mShop, cb.minX, baseY, cb.minZ, cb.maxX, baseY + wingH, cb.maxZ, 16f, wingH);
                        AddParapetAndRoof(mStone, mRoof, cb.minX, cb.minZ, cb.maxX, cb.maxZ, baseY + wingH, 0.55f);
                        // Projecting bronze pergola / sun canopy overhang
                        AddBoxSolid(mRoof, cb.minX - 1.2f, baseY + 4.3f, cb.minZ - 1.2f, cb.maxX + 1.2f, baseY + 4.6f, cb.maxZ + 1.2f, 0.2f);

                        var partCol = colGo.AddComponent<BoxCollider>();
                        partCol.center = new Vector3(cb.Center.x, baseY + wingH * 0.5f, cb.Center.y);
                        partCol.size = new Vector3(cb.Width, wingH, cb.Depth);
                    }
                    // Patio seating & planters inside courtyard corner
                    SpawnProp(PropKind.PlanterRound, parent, new Vector3(cx + 8f, CityRoadMeshBuilder.ApronY, cz - 8f), 0f, 1.0f, sharedCache);
                    SpawnProp(PropKind.BenchModern, parent, new Vector3(cx + 4f, CityRoadMeshBuilder.ApronY, cz - 4f), 45f, 0.65f, sharedCache);
                    continue;
                }

                // Default parcel BoxCollider
                var col = colGo.AddComponent<BoxCollider>();
                col.center = new Vector3(cx, baseY + h * 0.5f, cz);
                col.size = new Vector3(w, h, d);

                // 2. Local Mosque (uniformly scaled dome + clean limestone prayer hall + sleek minaret!)
                if (b.id == "RS-LocalMosque")
                {
                    float hx = w * 0.44f, hz = d * 0.44f;
                    AddFacadeBox(mVilla, cx - hx, baseY, cz - hz, cx + hx, baseY + 10.5f, cz + hz, 16f, 10f);
                    AddParapetAndRoof(mStone, mRoof, cx - hx, cz - hz, cx + hx, cz + hz, baseY + 10.5f, 1.1f);
                    // Stepped dome pedestal & dome crown
                    AddBoxSolid(mStone, cx - 10f, baseY + 10.5f, cz - 10f, cx + 10f, baseY + 13.5f, cz + 10f, 0.12f);
                    AddBoxSolid(mBeacon, cx - 7f, baseY + 13.5f, cz - 7f, cx + 7f, baseY + 18.0f, cz + 7f, 0.12f);
                    // Tall slender Gulf minaret at SE corner
                    float mx = cx + hx - 2.6f, mz = cz - hz + 2.6f;
                    AddBoxSolid(mStone, mx - 2.2f, baseY, mz - 2.2f, mx + 2.2f, baseY + 30f, mz + 2.2f, 0.12f);
                    AddBoxSolid(mStone, mx - 2.8f, baseY + 23f, mz - 2.8f, mx + 2.8f, baseY + 24.2f, mz + 2.8f, 0.12f);
                    AddBoxSolid(mBeacon, mx - 1.3f, baseY + 30f, mz - 1.3f, mx + 1.3f, baseY + 34.5f, mz + 1.3f, 0.2f);
                    continue;
                }

                // 3. Parking Decks (DT-Parking, CM-Park)
                if (b.category == (int)BuildingCategory.Public && b.modularKitId.Contains("parking"))
                {
                    float minX = cx - w * 0.5f, maxX = cx + w * 0.5f;
                    float minZ = cz - d * 0.5f, maxZ = cz + d * 0.5f;
                    AddFacadeBox(mPark, minX, baseY, minZ, maxX, baseY + h, maxZ, 16f, 12f);
                    AddParapetAndRoof(mStone, mRoof, minX, minZ, maxX, maxZ, baseY + h, 1.0f);
                    // Corner concrete stairwell core
                    AddBoxSolid(mStone, minX, baseY, minZ, minX + 7f, baseY + h + 2.8f, minZ + 7f, 0.12f);
                    continue;
                }

                // 4. Gulf Residential Villas (RS-V1..V8) — sleek courtyard villa + pergola + yard palm!
                if (b.category == (int)BuildingCategory.Villa)
                {
                    float vw = Mathf.Min(w, 19f);
                    float vd = Mathf.Min(d, 22f);
                    float vh = Mathf.Clamp(h, 7.6f, 9.2f);
                    float vx0 = cx - vw * 0.5f, vx1 = cx + vw * 0.5f;
                    float vz0 = cz - vd * 0.35f, vz1 = vz0 + vd * 0.85f;
                    AddFacadeBox(mVilla, vx0, baseY, vz0, vx1, baseY + vh, vz1, 16f, 8.5f);
                    AddParapetAndRoof(mStone, mRoof, vx0, vz0, vx1, vz1, baseY + vh, 0.65f);
                    // Upper setback suite wing for rich architectural silhouette
                    AddFacadeBox(mVilla, vx0 + 1.5f, baseY + vh, vz0 + 2f, vx1 - 4.5f, baseY + vh + 3.2f, vz1 - 4f, 16f, 8.5f);
                    AddParapetAndRoof(mStone, mRoof, vx0 + 1.5f, vz0 + 2f, vx1 - 4.5f, vz1 - 4f, baseY + vh + 3.2f, 0.45f);
                    // Shaded carport / terrace pergola next to entry
                    AddBoxSolid(mStone, vx0 - 1.0f, baseY + 3.2f, vz0 - 4.8f, vx0 + 6.5f, baseY + 3.55f, vz0 + 0.2f, 0.2f);
                    SpawnProp(PropKind.DatePalm, parent, new Vector3(cx + vw * 0.32f, CityRoadMeshBuilder.ApronY, cz - vd * 0.38f), (cx + cz) * 3f, 7.8f, sharedCache);
                    continue;
                }

                // 5. Residential Apartments (RS-A1..A4) — split HUGE parcels into paired courtyard blocks! ZERO stretching!
                if (b.category == (int)BuildingCategory.Apartment)
                {
                    float minX = cx - w * 0.5f, maxX = cx + w * 0.5f;
                    float minZ = cz - d * 0.5f, maxZ = cz + d * 0.5f;
                    if (d >= 70f)
                    {
                        // Twin 26-34m deep apartment wings flanking a landscaped central courtyard!
                        float wingD = (d - 16f) * 0.5f;
                        AddApartmentBlock(mShop, facadeMesh, mStone, mRoof, minX, minZ, maxX, minZ + wingD, baseY, h);
                        AddApartmentBlock(mShop, facadeMesh, mStone, mRoof, minX, maxZ - wingD, maxX, maxZ, baseY, h + 4f);
                        AddRoofClutter(mStone, minX, minZ, maxX, minZ + wingD, baseY + h + 0.9f, variant.RoofClutter, b.variantSeed);
                        AddRoofClutter(mStone, minX, maxZ - wingD, maxX, maxZ, baseY + h + 4.9f, variant.RoofClutter, b.variantSeed + 7);
                        SpawnProp(PropKind.DatePalm, parent, new Vector3(cx - w * 0.22f, CityRoadMeshBuilder.ApronY, cz), 25f, 9.0f, sharedCache);
                        SpawnProp(PropKind.DatePalm, parent, new Vector3(cx + w * 0.22f, CityRoadMeshBuilder.ApronY, cz), 140f, 8.6f, sharedCache);
                    }
                    else
                    {
                        AddApartmentBlock(mShop, facadeMesh, mStone, mRoof, minX, minZ, maxX, maxZ, baseY, h);
                        AddRoofClutter(mStone, minX, minZ, maxX, maxZ, baseY + h + 0.9f, variant.RoofClutter, b.variantSeed);
                    }
                    continue;
                }

                // 6. Twin Luxury Spire Hotel (DT-SpireHotel 136x68x48) — single-story retail podium + glass mezzanine + twin towers + sky-bridge!
                if (b.id == "DT-SpireHotel")
                {
                    float minX = cx - w * 0.5f, maxX = cx + w * 0.5f;
                    float minZ = cz - d * 0.5f, maxZ = cz + d * 0.5f;
                    const float shopH = 5.2f;
                    const float mezH = 3.2f;
                    AddFacadeBox(mShop, minX, baseY, minZ, maxX, baseY + shopH, maxZ, 16f, shopH);
                    AddBoxSolid(mStone, minX - 0.5f, baseY + shopH, minZ - 0.5f, maxX + 0.5f, baseY + shopH + 0.6f, maxZ + 0.5f, 0.1f);
                    AddFacadeBox(mGlass, minX + 0.4f, baseY + shopH + 0.6f, minZ + 0.4f, maxX - 0.4f, baseY + shopH + 0.6f + mezH, maxZ - 0.4f, 16f, 24f);
                    AddBoxSolid(mStone, minX - 0.6f, baseY + shopH + 0.6f + mezH, minZ - 0.6f, maxX + 0.6f, baseY + shopH + 1.4f + mezH, maxZ + 0.6f, 0.1f);
                    float yPod = baseY + shopH + 1.4f + mezH;
                    float towerH = h - (shopH + 1.4f + mezH);
                    // Twin sleek glass wings leaving grand sunlit center atrium
                    AddSteppedGlassTower(mGlass, mStone, mRoof, mBeacon, minX + 6f, minZ + 5f, cx - 10f, maxZ - 5f, yPod, towerH);
                    AddSteppedGlassTower(mGlass, mStone, mRoof, mBeacon, cx + 10f, minZ + 5f, maxX - 6f, maxZ - 5f, yPod, towerH + 8f);
                    // Signature elevated sky-bridge connecting both hotel wings
                    AddFacadeBox(mGlass, cx - 11f, yPod + towerH * 0.55f, cz - 7f, cx + 11f, yPod + towerH * 0.55f + 7.5f, cz + 7f, 16f, 24f);
                    AddBoxSolid(mBeacon, cx - 11f, yPod + towerH * 0.55f - 0.5f, cz - 7.3f, cx + 11f, yPod + towerH * 0.55f, cz + 7.3f, 0.1f);
                    continue;
                }

                // 7. Downtown Hero Skyscrapers (DT-T1..T4): single-story Shopfront + Glass Mezzanine Podium + uniformly-scaled solid Dubai GLB tower!
                if (b.category == (int)BuildingCategory.Skyscraper)
                {
                    float minX = cx - w * 0.5f, maxX = cx + w * 0.5f;
                    float minZ = cz - d * 0.5f, maxZ = cz + d * 0.5f;
                    float podH = Mathf.Clamp(b.podiumHeightM, 6.0f, 10.5f);
                    const float shopH = 5.2f;
                    AddFacadeBox(mShop, minX, baseY, minZ, maxX, baseY + shopH, maxZ, 16f, shopH);
                    AddBoxSolid(mStone, minX - 0.45f, baseY + shopH, minZ - 0.45f, maxX + 0.45f, baseY + shopH + 0.6f, maxZ + 0.45f, 0.1f);
                    float yPod = baseY + shopH + 0.6f;
                    float mezH = podH - shopH;
                    if (mezH >= 1.2f)
                    {
                        AddFacadeBox(mGlass, minX + 0.4f, yPod, minZ + 0.4f, maxX - 0.4f, yPod + mezH, maxZ - 0.4f, 16f, 24f);
                        AddBoxSolid(mStone, minX - 0.5f, yPod + mezH, minZ - 0.5f, maxX + 0.5f, yPod + mezH + 0.7f, maxZ + 0.5f, 0.1f);
                        yPod += mezH + 0.7f;
                    }

                    GameObject prefab = FindKitPrefab(b.modularKitId);
                    if (prefab != null)
                    {
                        var inst = Instantiate(prefab, parent);
                        inst.name = $"{b.id}_TowerGLB";
                        inst.transform.position = new Vector3(cx, yPod, cz);
                        inst.transform.rotation = Quaternion.Euler(0f, b.rotYDeg, 0f);
                        // STRICT uniform horizontal scaling (zero stretching distortion!)
                        FitUniformFootprintNoStretch(inst, w * 0.84f, h - (yPod - baseY), d * 0.84f, yPod);
                        AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                            inst, _nightWindowMaterials, Color.white, 0.16f, trimSmallShadows: true, materialCache: sharedCache);
                    }
                    else
                    {
                        AddSteppedGlassTower(mGlass, mStone, mRoof, mBeacon, minX + 6f, minZ + 6f, maxX - 6f, maxZ - 6f, yPod, h - (yPod - baseY));
                    }

                    // Attach grand sculpted mall entrance canopy to DT-T2 south podium facing Grand Central Blvd
                    if (b.id == "DT-T2")
                    {
                        GameObject entPrefab = FindKitPrefab("kit_mall_entrance");
                        if (entPrefab != null)
                        {
                            var ent = Instantiate(entPrefab, parent);
                            ent.name = "DT-T2_GrandEntrance";
                            ent.transform.position = new Vector3(cx, baseY, minZ - 4.2f);
                            ent.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                            FitUniformFootprintNoStretch(ent, 20.0f, 10.5f, 11.2f, baseY);
                            AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                                ent, _nightWindowMaterials, Color.white, 0.18f, trimSmallShadows: true, materialCache: sharedCache);
                        }
                    }
                    continue;
                }

                // 8. Hero Luxury Mall (CM-B1) — real 3D architectural mall facing North (+Z) onto Grand Central Blvd
                if (b.id == "CM-B1")
                {
                    GameObject mallPrefab = FindKitPrefab("kit_luxury_mall");
                    if (mallPrefab != null)
                    {
                        var mall = Instantiate(mallPrefab, parent);
                        mall.name = "CM-B1_LuxuryMall";
                        float mallZ = br.maxZ - 20f;
                        mall.transform.position = new Vector3(cx, baseY, mallZ);
                        mall.transform.rotation = Quaternion.Euler(0f, 0f, 0f); // Doors & Mall_Sign face +Z (Grand Central Blvd)
                        FitUniformFootprintNoStretch(mall, w * 0.96f, 29f, d * 0.72f, baseY);
                        AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                            mall, _nightWindowMaterials, Color.white, 0.16f, trimSmallShadows: true, materialCache: sharedCache);
                        Bounds mb = AssetGroundingUtility.CalculateWorldBounds(mall);
                        col.center = mb.center;
                        col.size = new Vector3(mb.size.x * 0.95f, mb.size.y, mb.size.z * 0.92f);
                        continue;
                    }
                }

                // 9. Commercial Offices, Retail Blocks & Mall (DT-O1/O2, CM-Mall, DT-Podium, CM-R1/R2)
                {
                    float minX = cx - w * 0.5f, maxX = cx + w * 0.5f;
                    float minZ = cz - d * 0.5f, maxZ = cz + d * 0.5f;
                    float shopH = 5.2f;
                    AddFacadeBox(mShop, minX, baseY, minZ, maxX, baseY + shopH, maxZ, 16f, shopH);
                    AddBoxSolid(mStone, minX - 0.45f, baseY + shopH, minZ - 0.45f, maxX + 0.45f, baseY + shopH + 0.70f, maxZ + 0.45f, 0.1f);
                    float yUpper = baseY + shopH + 0.70f;
                    float remH = Mathf.Max(4.5f, h - shopH - 0.70f);

                    if (b.category == (int)BuildingCategory.Office)
                        AddSteppedGlassTower(mGlass, mStone, mRoof, mBeacon, minX + 1.5f, minZ + 1.5f, maxX - 1.5f, maxZ - 1.5f, yUpper, remH);
                    else
                    {
                        AddFacadeBox(mRes, minX + 0.8f, yUpper, minZ + 0.8f, maxX - 0.8f, yUpper + remH, maxZ - 0.8f, 16f, 20f);
                        AddParapetAndRoof(mStone, mRoof, minX + 0.8f, minZ + 0.8f, maxX - 0.8f, maxZ - 0.8f, yUpper + remH, 0.9f);
                        // Rooftop HVAC mechanical penthouse
                        AddBoxSolid(mStone, cx - w * 0.16f, yUpper + remH, cz - d * 0.14f, cx + w * 0.16f, yUpper + remH + 3.2f, cz + d * 0.14f, 0.15f);
                    }
                }
            }

            // Emit 1 single batched MeshRenderer per material for ALL buildings in this chunk!
            BuildCoreMeshObject($"{chk.chunkKey}_GlassTowers", parent, mGlass, matGlass, bldgLayer, false, true);
            BuildCoreMeshObject($"{chk.chunkKey}_Residential", parent, mRes, matRes, bldgLayer, false, true);
            BuildCoreMeshObject($"{chk.chunkKey}_Villas", parent, mVilla, matVilla, bldgLayer, false, true);
            BuildCoreMeshObject($"{chk.chunkKey}_Shopfronts", parent, mShop, matShop, bldgLayer, false, true);
            BuildCoreMeshObject($"{chk.chunkKey}_ParkingDecks", parent, mPark, matPark, bldgLayer, false, true);
            BuildCoreMeshObject($"{chk.chunkKey}_StoneTrim", parent, mStone, matStone, bldgLayer, false, false);
            BuildCoreMeshObject($"{chk.chunkKey}_Roofs", parent, mRoof, matRoof, bldgLayer, false, false);
            BuildCoreMeshObject($"{chk.chunkKey}_Beacons", parent, mBeacon, matBeacon, bldgLayer, false, false);
        }

        private void BuildLandmarks(
            Transform parent, int bldgLayer,
            Material matShop, Material matGlass, Material matStone, Material matRoof, Material matBeacon,
            Dictionary<Material, Material> sharedCache)
        {
            if (_manifest.landmarks == null || _manifest.landmarkFootprints == null) return;
            var fpMap = new Dictionary<string, BuildingFootprintDto>(StringComparer.Ordinal);
            foreach (var fp in _manifest.landmarkFootprints) fpMap[fp.id] = fp;

            foreach (var lm in _manifest.landmarks)
            {
                if (lm.id != "lm_novara_spire") continue;
                if (!fpMap.TryGetValue(lm.footprintId, out var fp)) continue;
                RectXZDto br = fp.boundingRectXZ;
                Vec3Dto pivot = WorldCoordinatesDto.ComputePlacementPivot(
                    lm.footprintCentroidXZ, lm.groundY, lm.assetPivotOffsetXYZ, 1f, lm.rotYDeg);

                var root = new GameObject(lm.id);
                root.transform.SetParent(parent, false);
                root.transform.position = new Vector3(pivot.x, pivot.y, pivot.z);
                root.transform.rotation = Quaternion.Euler(0f, lm.rotYDeg, 0f);
                root.layer = bldgLayer;
                root.isStatic = true;

                // Illuminated single-story retail + glass atrium lobby podium base around Novara Spire
                var pShop = new CoreMeshData();
                var pGlass = new CoreMeshData();
                var pStone = new CoreMeshData();
                var pRoof = new CoreMeshData();
                float hw = br.Width * 0.46f, hd = br.Depth * 0.46f;
                const float shopH = 5.2f;
                AddFacadeBox(pShop, pivot.x - hw, lm.groundY, pivot.z - hd, pivot.x + hw, lm.groundY + shopH, pivot.z + hd, 16f, shopH);
                AddBoxSolid(pStone, pivot.x - hw - 0.5f, lm.groundY + shopH, pivot.z - hd - 0.5f, pivot.x + hw + 0.5f, lm.groundY + shopH + 0.6f, pivot.z + hd + 0.5f, 0.1f);
                AddFacadeBox(pGlass, pivot.x - hw + 0.6f, lm.groundY + shopH + 0.6f, pivot.z - hd + 0.6f, pivot.x + hw - 0.6f, lm.groundY + 11f, pivot.z + hd - 0.6f, 16f, 24f);
                AddParapetAndRoof(pStone, pRoof, pivot.x - hw, pivot.z - hd, pivot.x + hw, pivot.z + hd, lm.groundY + 11f, 1.2f);
                BuildCoreMeshObject("NovaraSpire_PodiumShop", parent, pShop, matShop, bldgLayer, false, true);
                BuildCoreMeshObject("NovaraSpire_PodiumGlass", parent, pGlass, matGlass, bldgLayer, false, true);
                BuildCoreMeshObject("NovaraSpire_PodiumTrim", parent, pStone, matStone, bldgLayer, false, false);
                BuildCoreMeshObject("NovaraSpire_PodiumRoof", parent, pRoof, matRoof, bldgLayer, false, false);

                GameObject spireEntPrefab = FindKitPrefab("kit_mall_entrance");
                if (spireEntPrefab != null)
                {
                    var ent = Instantiate(spireEntPrefab, parent);
                    ent.name = "NovaraSpire_GrandEntrance";
                    ent.transform.position = new Vector3(pivot.x, lm.groundY, pivot.z - hd - 4.8f);
                    ent.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    FitUniformFootprintNoStretch(ent, 20.5f, 10.8f, 11.4f, lm.groundY);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                        ent, _nightWindowMaterials, Color.white, 0.18f, trimSmallShadows: true, materialCache: sharedCache);
                }

                GameObject spirePrefab = FindKitPrefab(lm.prefabKey) ?? FindKitPrefab("kit_glass_tower_a");
                if (spirePrefab != null)
                {
                    var inst = Instantiate(spirePrefab, root.transform);
                    inst.name = "NovaraSpireVisual";
                    FitUniformFootprintNoStretch(inst, br.Width * 0.90f, lm.heightM - 10f, br.Depth * 0.90f, lm.groundY + 10f);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                        inst, _nightWindowMaterials, Color.white, 0.25f, trimSmallShadows: false, materialCache: sharedCache);
                }

                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, lm.heightM * 0.5f, 0f);
                col.size = new Vector3(br.Width * 0.86f, lm.heightM, br.Depth * 0.86f);
            }
        }

        private void BuildChunkVegetation(CityChunkDto chk, Transform parent, Dictionary<Material, Material> sharedCache)
        {
            if (chk.vegetation == null) return;
            foreach (var v in chk.vegetation)
            {
                // Replace blobby dark elm_tree.glb with crisp Gulf date_palm.glb for authentic Dubai atmosphere!
                bool isBroad = v.species == (int)VegetationSpecies.ElmTree;
                PropKind kind = isBroad ? PropKind.DatePalm : (v.species == (int)VegetationSpecies.DatePalm ? PropKind.DatePalm : PropKind.DatePalm);
                float h = 8.4f + ((Mathf.Abs(v.posXYZ.x * 0.13f + v.posXYZ.z * 0.17f)) % 3.2f);
                SpawnProp(kind, parent, new Vector3(v.posXYZ.x, v.posXYZ.y, v.posXYZ.z), v.rotYDeg, h * Mathf.Clamp(v.scale, 0.85f, 1.15f), sharedCache);
            }
        }

        private void BuildStreetLamps(List<Vec3Dto> lampPositions, Dictionary<Material, Material> sharedCache)
        {
            if (lampPositions == null) return;
            int step = Mathf.Max(1, lampPositions.Count / 26); // Cap count cleanly for Android Mali-G57 MC2
            for (int i = 0; i < lampPositions.Count; i += step)
            {
                Vec3Dto p = lampPositions[i];
                SpawnProp(PropKind.LampStreet, transform, new Vector3(p.x, p.y, p.z), 0f, 7.2f, sharedCache, true);
            }
        }

        private void BuildIntersectionSignalsAndRoundabout(Dictionary<Material, Material> sharedCache)
        {
            var corners = new (float x, float z, float yaw)[]
            {
                (31f, 113f, 180f), (5f, 87f, 0f), (5f, 113f, 90f), (31f, 87f, 270f)
            };
            foreach (var (x, z, yaw) in corners)
                SpawnProp(PropKind.TrafficLight, transform, new Vector3(x, 2.65f, z), yaw, 5.8f, sharedCache);

            // Roundabout landscaped centerpiece palms & planters at (200, 2.65, 100)
            SpawnProp(PropKind.DatePalm, transform, new Vector3(200f, 2.65f, 100f), 15f, 10.6f, sharedCache);
            SpawnProp(PropKind.DatePalm, transform, new Vector3(196.8f, 2.65f, 102.2f), 120f, 8.2f, sharedCache);
            SpawnProp(PropKind.DatePalm, transform, new Vector3(203.2f, 2.65f, 97.8f), 240f, 8.4f, sharedCache);
            SpawnProp(PropKind.PlanterRound, transform, new Vector3(195.5f, 2.65f, 97.5f), 0f, 0.9f, sharedCache);
            SpawnProp(PropKind.PlanterRound, transform, new Vector3(204.5f, 2.65f, 102.5f), 0f, 0.9f, sharedCache);
        }

        private void BuildStreetFurnitureAndParkedCars(Dictionary<Material, Material> sharedCache, int bldgLayer)
        {
            // Bus shelters & trash bins strictly centered on pr_cycle_28 sidewalks (S: Z=87.5..91.5, N: Z=111.5..115.5)
            SpawnProp(PropKind.BusShelter, transform, new Vector3(88f, 2.65f, 89.2f), 0f, 3.0f, sharedCache);
            SpawnProp(PropKind.BusShelter, transform, new Vector3(148f, 2.65f, 113.5f), 180f, 3.0f, sharedCache);
            SpawnProp(PropKind.TrashBin, transform, new Vector3(92f, 2.65f, 89.4f), 0f, 0.95f, sharedCache);
            SpawnProp(PropKind.TrashBin, transform, new Vector3(144f, 2.65f, 113.4f), 0f, 0.95f, sharedCache);
            SpawnProp(PropKind.StopSign, transform, new Vector3(312f, 2.65f, 89.0f), 270f, 2.8f, sharedCache);
            SpawnProp(PropKind.StopSign, transform, new Vector3(298f, 2.65f, 252f), 90f, 2.8f, sharedCache);

            // Palms framing Hero Car Lay-by & Grand Central Blvd landscaped median/sidewalks
            var blvdPalms = new (float x, float z, float h)[]
            {
                (-10f, 89.0f, 9.5f), (-44f, 89.0f, 9.0f), (-66f, 89.0f, 10.2f),
                (48f, 100f, 9.4f), (88f, 100f, 10.0f), (128f, 100f, 9.2f), (166f, 100f, 9.8f),
                (238f, 100f, 9.5f), (274f, 100f, 10.2f),
                (56f, 113.6f, 9.0f), (110f, 113.6f, 9.6f), (255f, 113.6f, 9.2f)
            };
            foreach (var (x, z, h) in blvdPalms)
                SpawnProp(PropKind.DatePalm, transform, new Vector3(x, 2.65f, z), (x * 7f) % 360f, h, sharedCache);

            // Parked luxury supercars — ALL drivable (dormant kinematic until entered = zero idle physics cost!)
            if (parkedCarPrefabs == null || parkedCarPrefabs.Length == 0) return;
            int vLayer = LayerOrDefault("Vehicle");
            var spots = new (float x, float z, float yaw)[]
            {
                (-20.6f, 90.0f, 90f), // Right beside Hero Roadster in Grand Central Blvd lay-by!
                (52f, 240.9f, 90f),
                (82f, 240.9f, 90f),
                (142f, 240.9f, 90f),
                (236f, 240.9f, 90f),
                (268f, 240.9f, 90f),
                (118f, 249.1f, -90f),
                (252f, 249.1f, -90f),
                (309.1f, 148f, 0f),
                (309.1f, 182f, 0f),
                (309.1f, 214f, 0f),
                (300.9f, 162f, 180f),
                (13.8f, 152f, 180f),
                (13.8f, 198f, 180f),
                (22.2f, 174f, 0f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                GameObject carPrefab = parkedCarPrefabs[i % parkedCarPrefabs.Length];
                if (carPrefab == null) continue;
                var (x, z, yaw) = spots[i];
                var holder = new GameObject($"ParkedCar_{i}") { tag = "Vehicle" };
                holder.transform.SetParent(transform, false);
                holder.transform.position = new Vector3(x, CityRoadMeshBuilder.RoadY, z);
                holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                holder.layer = vLayer;

                var inst = Instantiate(carPrefab, holder.transform);
                // Sculpted low-slung supercars look stretched if scaled to 1.48m tall; 1.34m keeps real ~4.7-5.0m proportions
                AssetGroundingUtility.FitHeightAndGround(inst, 1.34f, CityRoadMeshBuilder.RoadY);
                AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(inst, null, Color.white, 0f, true, sharedCache);

                var col = holder.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.68f, 0f);
                col.size = new Vector3(1.96f, 1.24f, 4.55f);

                var vc = holder.AddComponent<VehicleController>();
                vc.SetDormant(true);
            }
        }

        /// <summary>Rooftop mechanical clutter: water tanks / AC units that break up a flat roofline.</summary>
        private static void AddRoofClutter(CoreMeshData mStone, float minX, float minZ, float maxX, float maxZ,
            float y, int count, int seed)
        {
            if (count <= 0 || maxX - minX < 8f || maxZ - minZ < 8f) return;
            for (int i = 0; i < count; i++)
            {
                float fx = ShowcaseStreetPlan.Hash01(seed, i * 11 + 1);
                float fz = ShowcaseStreetPlan.Hash01(seed, i * 11 + 2);
                float sx = 1.8f + ShowcaseStreetPlan.Hash01(seed, i * 11 + 3) * 2.6f;
                float sz = 1.8f + ShowcaseStreetPlan.Hash01(seed, i * 11 + 4) * 2.6f;
                float hh = 0.9f + ShowcaseStreetPlan.Hash01(seed, i * 11 + 5) * 1.5f;
                float cx = Mathf.Lerp(minX + 4f, maxX - 4f, fx);
                float cz = Mathf.Lerp(minZ + 4f, maxZ - 4f, fz);
                AddBoxSolid(mStone, cx - sx * 0.5f, y, cz - sz * 0.5f, cx + sx * 0.5f, y + hh, cz + sz * 0.5f, 0.2f);
            }
        }

        /// <summary>
        /// Dresses Grand Central Blvd — the street the player and the hero car spawn on — with the props
        /// that make a street read as lived-in. Offsets come from the road profile in the city manifest,
        /// so props sit on the sidewalk band instead of the asphalt.
        /// </summary>
        private void DressShowcaseStreet(Dictionary<Material, Material> sharedCache)
        {
            if (_manifest == null || _manifest.roadSegments == null || _manifest.roadSegments.Length == 0) return;

            var line = new List<Vec2>();
            float rowWidth = 0f;
            float sidewalk = 0f;
            for (int i = 0; i < _manifest.roadSegments.Length; i++)
            {
                RoadSegmentDto seg = _manifest.roadSegments[i];
                if (seg == null || string.IsNullOrEmpty(seg.id) || !seg.id.StartsWith("rs_blvd", StringComparison.Ordinal)) continue;
                for (int c = 0; c < seg.controlPoints.Length; c++)
                {
                    Vec3Dto cp = seg.controlPoints[c];
                    var v = new Vec2(cp.x, cp.z);
                    if (line.Count == 0 || (line[line.Count - 1] - v).Length > 0.5f) line.Add(v);
                }
                if (rowWidth <= 0f) rowWidth = seg.derivedRowWidthM;
                if (sidewalk <= 0f) sidewalk = LookupSidewalkWidth(seg.profileId);
            }
            if (line.Count < 2) return;

            // Grand Central Blvd runs west -> east at a constant Z, so ordering by X gives a clean centerline.
            line.Sort((a, c) => a.X.CompareTo(c.X));

            var spec = new ShowcaseStreetSpec
            {
                RowHalfWidthM = rowWidth > 1f ? rowWidth * 0.5f : 14f,
                SidewalkWidthM = sidewalk > 0.5f ? sidewalk : 4f,
                LengthM = 210f,
                Seed = 20270101,
                MaxPlacements = 150,
                AvoidStationsM = BuildAvoidStations(line, _manifest)
            };

            List<StreetPropPlacement> placements = ShowcaseStreetPlan.Build(line, spec);
            float y = CityRoadMeshBuilder.SidewalkY + 0.02f;
            for (int i = 0; i < placements.Count; i++)
            {
                StreetPropPlacement pl = placements[i];
                SpawnProp(pl.Kind, transform, new Vector3(pl.X, y, pl.Z), pl.YawDeg, pl.HeightM, sharedCache,
                    pl.Kind == PropKind.LampStreet);
            }
            Debug.Log($"[NovaraCitySliceBuilder] Showcase street dressed: {placements.Count} props along {spec.LengthM:F0}m of Grand Central Blvd.");
        }

        private float LookupSidewalkWidth(string profileId)
        {
            if (_manifest == null || _manifest.roadProfiles == null) return 0f;
            for (int i = 0; i < _manifest.roadProfiles.Length; i++)
            {
                RoadProfileDto prof = _manifest.roadProfiles[i];
                if (prof == null || prof.profileId != profileId) continue;
                return Mathf.Max(prof.sidewalkLeftM, prof.sidewalkRightM);
            }
            return 0f;
        }

        private static float[] BuildAvoidStations(List<Vec2> line, CityManifestDto manifest)
        {
            if (manifest == null || manifest.intersections == null || manifest.intersections.Length == 0)
                return Array.Empty<float>();

            var stations = new List<float>();
            for (int i = 0; i < manifest.intersections.Length; i++)
            {
                IntersectionDto inter = manifest.intersections[i];
                if (inter == null) continue;
                var p = new Vec2(inter.centerXYZ.x, inter.centerXYZ.z);
                float station = ProjectStation(line, p);
                if (station > 0f) stations.Add(station);
            }
            return stations.ToArray();
        }

        private static float ProjectStation(List<Vec2> line, Vec2 point)
        {
            float best = -1f;
            float bestSqr = float.MaxValue;
            float acc = 0f;
            for (int i = 1; i < line.Count; i++)
            {
                Vec2 a = line[i - 1];
                Vec2 b = line[i];
                Vec2 ab = b - a;
                float segLen = ab.Length;
                if (segLen <= 1e-4f) continue;
                Vec2 ap = point - a;
                float t = Mathf.Clamp01((ap.X * ab.X + ap.Y * ab.Y) / (segLen * segLen));
                Vec2 proj = a + ab * t;
                float dSqr = (proj - point).LengthSquared;
                if (dSqr < bestSqr) { bestSqr = dSqr; best = acc + segLen * t; }
                acc += segLen;
            }
            return best;
        }

        private static void AddApartmentBlock(
            CoreMeshData mShop, CoreMeshData mFacade, CoreMeshData mStone, CoreMeshData mRoof,
            float minX, float minZ, float maxX, float maxZ, float baseY, float totalH)
        {
            const float shopH = 4.6f;
            AddFacadeBox(mShop, minX, baseY, minZ, maxX, baseY + shopH, maxZ, 16f, 4.6f);
            AddBoxSolid(mStone, minX - 0.35f, baseY + shopH, minZ - 0.35f, maxX + 0.35f, baseY + shopH + 0.65f, maxZ + 0.35f, 0.1f);
            float yUp = baseY + shopH + 0.65f;
            float resH = Mathf.Max(8f, totalH - shopH - 0.65f);
            AddFacadeBox(mFacade, minX + 0.5f, yUp, minZ + 0.5f, maxX - 0.5f, yUp + resH, maxZ - 0.5f, 16f, 20f);
            AddParapetAndRoof(mStone, mRoof, minX + 0.5f, minZ + 0.5f, maxX - 0.5f, maxZ - 0.5f, yUp + resH, 0.85f);
            // Rooftop mechanical room
            float cx = 0.5f * (minX + maxX), cz = 0.5f * (minZ + maxZ);
            AddBoxSolid(mStone, cx - 5f, yUp + resH, cz - 4f, cx + 5f, yUp + resH + 2.8f, cz + 4f, 0.15f);
        }

        private static void AddSteppedGlassTower(
            CoreMeshData mGlass, CoreMeshData mStone, CoreMeshData mRoof, CoreMeshData mBeacon,
            float minX, float minZ, float maxX, float maxZ, float baseY, float totalH)
        {
            float mainH = totalH * 0.78f;
            AddFacadeBox(mGlass, minX, baseY, minZ, maxX, baseY + mainH, maxZ, 16f, 24f);
            AddParapetAndRoof(mStone, mRoof, minX, minZ, maxX, maxZ, baseY + mainH, 0.9f);
            // Setback upper tier for authentic Dubai skyline silhouette
            float insetX = (maxX - minX) * 0.15f;
            float insetZ = (maxZ - minZ) * 0.15f;
            float topH = Mathf.Max(4f, totalH * 0.22f);
            AddFacadeBox(mGlass, minX + insetX, baseY + mainH, minZ + insetZ, maxX - insetX, baseY + mainH + topH, maxZ - insetZ, 16f, 24f);
            AddParapetAndRoof(mStone, mRoof, minX + insetX, minZ + insetZ, maxX - insetX, maxZ - insetZ, baseY + mainH + topH, 1.0f);
            // Subtle lit crown band around setback lip
            AddBoxSolid(mBeacon, minX + insetX - 0.15f, baseY + mainH + topH - 0.8f, minZ + insetZ - 0.15f,
                maxX - insetX + 0.15f, baseY + mainH + topH - 0.2f, maxZ - insetZ + 0.15f, 0.1f);
        }

        private static void AddParapetAndRoof(CoreMeshData mStone, CoreMeshData mRoof, float minX, float minZ, float maxX, float maxZ, float y, float h)
        {
            const float pt = 0.55f;
            AddBoxSolid(mRoof, minX + pt, y - 0.05f, minZ + pt, maxX - pt, y + 0.12f, maxZ - pt, 0.08f);
            AddBoxSolid(mStone, minX - 0.25f, y, minZ - 0.25f, maxX + 0.25f, y + h, minZ + pt, 0.12f);
            AddBoxSolid(mStone, minX - 0.25f, y, maxZ - pt, maxX + 0.25f, y + h, maxZ + 0.25f, 0.12f);
            AddBoxSolid(mStone, minX - 0.25f, y, minZ + pt, minX + pt, y + h, maxZ - pt, 0.12f);
            AddBoxSolid(mStone, maxX - pt, y, minZ + pt, maxX + 0.25f, y + h, maxZ - pt, 0.12f);
        }

        private static void AddFacadeBox(
            CoreMeshData mesh, float minX, float minY, float minZ, float maxX, float maxY, float maxZ,
            float tileWM, float tileHM)
        {
            float w = maxX - minX;
            float d = maxZ - minZ;
            float h = maxY - minY;
            float uW = Mathf.Max(0.5f, w / tileWM);
            float uD = Mathf.Max(0.5f, d / tileWM);
            float vH = Mathf.Max(0.5f, h / tileHM);

            // Top cap neutral corner
            mesh.AddQuad(
                new Vec3Dto(minX, maxY, minZ), new Vec3Dto(minX, maxY, maxZ),
                new Vec3Dto(maxX, maxY, maxZ), new Vec3Dto(maxX, maxY, minZ),
                new Vec3Dto(0f, 1f, 0f),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, 0.1f), new Vec2Dto(0.1f, 0.1f), new Vec2Dto(0.1f, 0f));
            // Front (-Z)
            mesh.AddQuad(
                new Vec3Dto(minX, minY, minZ), new Vec3Dto(minX, maxY, minZ),
                new Vec3Dto(maxX, maxY, minZ), new Vec3Dto(maxX, minY, minZ),
                new Vec3Dto(0f, 0f, -1f),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, vH), new Vec2Dto(uW, vH), new Vec2Dto(uW, 0f));
            // Back (+Z)
            mesh.AddQuad(
                new Vec3Dto(maxX, minY, maxZ), new Vec3Dto(maxX, maxY, maxZ),
                new Vec3Dto(minX, maxY, maxZ), new Vec3Dto(minX, minY, maxZ),
                new Vec3Dto(0f, 0f, 1f),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, vH), new Vec2Dto(uW, vH), new Vec2Dto(uW, 0f));
            // Left (-X)
            mesh.AddQuad(
                new Vec3Dto(minX, minY, maxZ), new Vec3Dto(minX, maxY, maxZ),
                new Vec3Dto(minX, maxY, minZ), new Vec3Dto(minX, minY, minZ),
                new Vec3Dto(-1f, 0f, 0f),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, vH), new Vec2Dto(uD, vH), new Vec2Dto(uD, 0f));
            // Right (+X)
            mesh.AddQuad(
                new Vec3Dto(maxX, minY, minZ), new Vec3Dto(maxX, maxY, minZ),
                new Vec3Dto(maxX, maxY, maxZ), new Vec3Dto(maxX, minY, maxZ),
                new Vec3Dto(1f, 0f, 0f),
                new Vec2Dto(0f, 0f), new Vec2Dto(0f, vH), new Vec2Dto(uD, vH), new Vec2Dto(uD, 0f));
        }

        private static void AddBoxSolid(
            CoreMeshData mesh, float minX, float minY, float minZ, float maxX, float maxY, float maxZ, float uvScale)
            => mesh.AddBox(minX, minY, minZ, maxX, maxY, maxZ, uvScale);

        /// <summary>
        /// Uniformly scales a GLB tower horizontally so its natural architectural proportions are NEVER stretched or squashed!
        /// </summary>
        private static void FitUniformFootprintNoStretch(GameObject root, float maxW, float targetH, float maxD, float groundY)
        {
            root.transform.localScale = Vector3.one;
            Bounds raw = AssetGroundingUtility.CalculateWorldBounds(root);
            float sx = maxW / Mathf.Max(raw.size.x, 0.01f);
            float sz = maxD / Mathf.Max(raw.size.z, 0.01f);
            float sHoriz = Mathf.Min(sx, sz);
            float sy = targetH / Mathf.Max(raw.size.y, 0.01f);
            // Allow at most mild 1.25x vertical elegance stretch relative to horizontal scale
            float sVert = Mathf.Clamp(sy, sHoriz * 0.80f, sHoriz * 1.28f);
            root.transform.localScale = new Vector3(sHoriz, sVert, sHoriz);

            Bounds scaled = AssetGroundingUtility.CalculateWorldBounds(root);
            Vector3 p = root.transform.position;
            p.x += (root.transform.position.x - scaled.center.x);
            p.z += (root.transform.position.z - scaled.center.z);
            p.y += (groundY - scaled.min.y);
            root.transform.position = p;
        }

        private void SpawnProp(
            PropKind kind, Transform parent, Vector3 pos, float yaw, float targetHeight,
            Dictionary<Material, Material> sharedCache, bool addLampAnchor = false)
        {
            GameObject prefab = FindPropPrefab(kind);
            var holder = new GameObject($"Prop_{kind}");
            holder.transform.SetParent(parent, false);
            holder.transform.position = pos;
            holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (prefab != null)
            {
                var inst = Instantiate(prefab, holder.transform);
                AssetGroundingUtility.FitHeightAndGround(inst, targetHeight, pos.y);
                AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                    inst, _lampBulbMaterials, Color.white, 0f, trimSmallShadows: true, materialCache: sharedCache);
            }
            if (addLampAnchor)
            {
                var anchor = new GameObject("LampLightAnchor").transform;
                anchor.SetParent(holder.transform, false);
                anchor.localPosition = new Vector3(0f, targetHeight - 0.35f, 0f);
                _streetLampPositions.Add(anchor);
            }
        }

        private static void BuildCoreMeshObject(
            string objName, Transform parent, CoreMeshData data, Material mat,
            int layer, bool addCollider, bool castShadows)
        {
            if (data == null || data.Triangles.Count < 3) return;
            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.layer = layer;
            go.isStatic = true;

            var mesh = new Mesh { name = objName };
            if (data.Vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            var verts = new Vector3[data.Vertices.Count];
            var norms = new Vector3[data.Normals.Count];
            var uvs = new Vector2[data.UVs.Count];
            for (int i = 0; i < data.Vertices.Count; i++)
            {
                verts[i] = new Vector3(data.Vertices[i].x, data.Vertices[i].y, data.Vertices[i].z);
                norms[i] = new Vector3(data.Normals[i].x, data.Normals[i].y, data.Normals[i].z);
                uvs[i] = new Vector2(data.UVs[i].x, data.UVs[i].y);
            }
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = data.Triangles.ToArray();
            mesh.RecalculateBounds();

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;

            if (addCollider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = false;
            }
        }

        private static void BuildFlatBox(
            string name, Transform parent, Vector3 center, Vector3 size, Material mat, int layer, bool receiveShadows)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.layer = layer;
            go.isStatic = true;
            var mr = go.GetComponent<Renderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
        }

        private GameObject FindKitPrefab(string kitId)
        {
            for (int i = 0; i < modularPrefabs.Count; i++)
                if (modularPrefabs[i] != null && modularPrefabs[i].kitId == kitId && modularPrefabs[i].prefab != null)
                    return modularPrefabs[i].prefab;
            return null;
        }

        private GameObject FindPropPrefab(PropKind kind)
        {
            for (int i = 0; i < propPrefabs.Count; i++)
                if (propPrefabs[i] != null && propPrefabs[i].kind == kind && propPrefabs[i].prefab != null)
                    return propPrefabs[i].prefab;
            return null;
        }

        private static int LayerOrDefault(string name)
        {
            int idx = LayerMask.NameToLayer(name);
            return idx >= 0 ? idx : 0;
        }

        private void ClearChildren()
        {
            _chunkRoots.Clear();
            _streetLampPositions.Clear();
            _nightWindowMaterials.Clear();
            _lampBulbMaterials.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroySafe(transform.GetChild(i).gameObject);
        }

        private static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
