using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Novara.CityCore.Generation;
using Novara.CityData;
using Novara.CityValidator;
using Novara.Core;
using Novara.Simulation;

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

        [Header("PBR Textures")]
        [SerializeField] private Texture2D asphaltAlbedo;
        [SerializeField] private Texture2D asphaltNormal;
        [SerializeField] private Texture2D pavingAlbedo;
        [SerializeField] private Texture2D pavingNormal;
        [SerializeField] private Texture2D groundAlbedo;
        [SerializeField] private Texture2D plazaAlbedo;
        [SerializeField] private Texture2D grassAlbedo;

        [Header("Modular Kits & Props")]
        [SerializeField] private List<KitPrefabEntry> modularPrefabs = new List<KitPrefabEntry>();
        [SerializeField] private List<CityDistrictManager.PropPrefabEntry> propPrefabs = new List<CityDistrictManager.PropPrefabEntry>();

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

        public void SetPrefabs(List<KitPrefabEntry> kits, List<CityDistrictManager.PropPrefabEntry> props)
        {
            modularPrefabs = kits ?? new List<KitPrefabEntry>();
            propPrefabs = props ?? new List<CityDistrictManager.PropPrefabEntry>();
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

            // Shared materials (1 material per surface -> huge Draw Call savings on mobile!)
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
                grassAlbedo != null ? new Color(0.88f, 0.95f, 0.85f) : new Color(0.30f, 0.48f, 0.26f),
                0.12f, 0f, grassAlbedo, null, Vector2.one);
            var matCycle = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_CyclePath", new Color(0.11f, 0.49f, 0.47f), 0.24f, 0f);
            var matSouq = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_SouqPaving",
                plazaAlbedo != null ? new Color(0.96f, 0.90f, 0.78f) : new Color(0.84f, 0.75f, 0.60f),
                0.22f, 0f, plazaAlbedo, null, Vector2.one);
            var matMarkings = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_Markings", new Color(0.96f, 0.95f, 0.90f), 0.10f, 0f);
            var matSkyline = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_HLOD3_Skyline", new Color(0.64f, 0.70f, 0.78f), 0.15f, 0.15f);
            var matGround = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_DesertApron",
                groundAlbedo != null ? new Color(0.95f, 0.91f, 0.84f) : new Color(0.78f, 0.71f, 0.60f),
                0.08f, 0f, groundAlbedo, null, new Vector2(85f, 85f));
            var matPlaza = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_Plaza",
                plazaAlbedo != null ? new Color(0.98f, 0.96f, 0.92f) : new Color(0.86f, 0.82f, 0.74f),
                0.24f, 0f, plazaAlbedo, pavingNormal, new Vector2(12f, 12f));
            var matPodium = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_PodiumStone", new Color(0.84f, 0.80f, 0.72f), 0.25f, 0.05f);
            var matGlass = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_ModernGlass", new Color(0.24f, 0.44f, 0.62f), 0.85f, 0.25f);
            var matTrim = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_MetalTrim", new Color(0.32f, 0.36f, 0.40f), 0.48f, 0.70f);
            var matBeacon = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_Beacon", new Color(0.98f, 0.84f, 0.56f), 0.6f, 0f);
            var matBulb = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Slice_LampBulb", new Color(1.0f, 0.90f, 0.66f), 0.4f, 0f);
            _nightWindowMaterials.Add(matBeacon);
            _lampBulbMaterials.Add(matBulb);

            // 1. Vast desert limestone ground apron (1800x1800m, eliminates abrupt world cliff)
            BuildFlatBox("Slice_GroundApron", transform, new Vector3(150f, 2.39f, 150f), new Vector3(1800f, 0.10f, 1800f), matGround, gndLayer, true);

            // 2. Pure-C# road network, intersections, roundabout, cycle lane, lay-by & distant HLOD3 skyline (7 Draw Calls total!)
            CitySliceMeshBundle bundle = CityRoadMeshBuilder.Build(_manifest, chunkArr);
            BuildCoreMeshObject("Slice_Asphalt", transform, bundle.Asphalt, matAsphalt, roadLayer, true, false);
            BuildCoreMeshObject("Slice_Sidewalks", transform, bundle.Sidewalks, matSidewalk, swLayer, true, false);
            BuildCoreMeshObject("Slice_Medians", transform, bundle.Medians, matMedian, swLayer, true, false);
            BuildCoreMeshObject("Slice_CyclePath", transform, bundle.CyclePath, matCycle, swLayer, true, false);
            BuildCoreMeshObject("Slice_SouqPaving", transform, bundle.SouqPaving, matSouq, swLayer, true, false);
            BuildCoreMeshObject("Slice_Markings", transform, bundle.Markings, matMarkings, 0, false, false);
            BuildCoreMeshObject("Slice_HLOD3_DistantSkyline", transform, bundle.DistantSkyline, matSkyline, 0, false, false);

            _trafficLoopWaypoints.Clear();
            foreach (var wp in bundle.TrafficLoopWaypoints)
                _trafficLoopWaypoints.Add(new Vector2(wp.x, wp.y));

            // 3. Build 3x3 chunk hierarchy (chk_07_07 .. chk_09_09)
            for (int i = 0; i < chunkArr.Length; i++)
            {
                CityChunkDto chk = chunkArr[i];
                var chkGo = new GameObject($"Chunk_{chk.chunkKey}");
                chkGo.transform.SetParent(transform, false);
                _chunkRoots[chk.chunkKey] = chkGo;

                BuildChunkPublicSpaces(chk, chkGo.transform, matPlaza, matMedian, swLayer, sharedCache);
                BuildChunkBuildings(chk, chkGo.transform, bldgLayer, matPodium, matGlass, matTrim, matBeacon, sharedCache);
                BuildChunkVegetation(chk, chkGo.transform, sharedCache);
            }

            // 4. Build Hero Landmark: Novara Spire (260m) using exact WorldCoordinatesDto.ComputePlacementPivot
            BuildLandmarks(transform, bldgLayer, matPodium, matGlass, matTrim, matBeacon, sharedCache);

            // 5. Build Street Lamps & Roundabout Palms & Main 4-Way Signals
            BuildStreetLamps(bundle.StreetLampPositions, matBulb, sharedCache);
            BuildIntersectionSignalsAndRoundabout(sharedCache);
        }

        public void UpdateChunkStreaming(Vector3 focusWorldPos, float activeRadiusMeters = 620f)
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
                Material mat = ps.spaceType == (int)PublicSpaceType.PocketPark || ps.spaceType == (int)PublicSpaceType.Park
                    ? matGrass : matPlaza;
                float topY = ps.surfaceElevationY;
                BuildFlatBox(ps.id, parent, new Vector3(br.Center.x, topY - 0.05f, br.Center.y),
                    new Vector3(br.Width, 0.10f, br.Depth), mat, swLayer, true);

                // Central fountain & benches for Civic Fountain Plaza
                if (ps.id == "ps_civic_fountain_plaza")
                {
                    SpawnProp(PropKind.Fountain, parent, new Vector3(-43f, topY, 44f), 0f, 2.4f, sharedCache);
                    SpawnProp(PropKind.BenchModern, parent, new Vector3(-43f, topY, 37.5f), 0f, 0.6f, sharedCache);
                    SpawnProp(PropKind.BenchModern, parent, new Vector3(-43f, topY, 50.5f), 180f, 0.6f, sharedCache);
                    SpawnProp(PropKind.BenchModern, parent, new Vector3(-36.5f, topY, 44f), 270f, 0.6f, sharedCache);
                    SpawnProp(PropKind.BenchModern, parent, new Vector3(-49.5f, topY, 44f), 90f, 0.6f, sharedCache);
                    SpawnProp(PropKind.LampClassic, parent, new Vector3(-28f, topY, 72f), 0f, 4.2f, sharedCache, true);
                    SpawnProp(PropKind.LampClassic, parent, new Vector3(-58f, topY, 72f), 0f, 4.2f, sharedCache, true);
                }
                else if (ps.id == "ps_al_nakheel_pocket_park")
                {
                    SpawnProp(PropKind.BenchPark, parent, new Vector3(346f, topY, 175f), 90f, 0.85f, sharedCache);
                    SpawnProp(PropKind.BenchPark, parent, new Vector3(366f, topY, 175f), 270f, 0.85f, sharedCache);
                    SpawnProp(PropKind.LampClassic, parent, new Vector3(356f, topY, 152f), 0f, 4.0f, sharedCache, true);
                }
            }
        }

        private void BuildChunkBuildings(
            CityChunkDto chk, Transform parent, int bldgLayer,
            Material matPodium, Material matGlass, Material matTrim, Material matBeacon,
            Dictionary<Material, Material> sharedCache)
        {
            if (chk.buildings == null || chk.buildingFootprints == null) return;
            var fpMap = new Dictionary<string, BuildingFootprintDto>(StringComparer.Ordinal);
            foreach (var fp in chk.buildingFootprints) fpMap[fp.id] = fp;

            foreach (var b in chk.buildings)
            {
                if (!fpMap.TryGetValue(b.footprintId, out var fp)) continue;
                RectXZDto br = fp.boundingRectXZ;
                Vec3Dto pivot = WorldCoordinatesDto.ComputePlacementPivot(
                    fp.centroidXZ, 2.50f, b.assetPivotOffsetXYZ, 1f, b.rotYDeg);

                var root = new GameObject(b.id);
                root.transform.SetParent(parent, false);
                root.transform.position = new Vector3(pivot.x, pivot.y, pivot.z);
                root.transform.rotation = Quaternion.Euler(0f, b.rotYDeg, 0f);
                root.layer = bldgLayer;
                root.isStatic = true;

                // Use CompoundBoxes architectural build for concave buildings (e.g. L-shaped CM-Cafe!)
                if (b.collisionMode == (int)CollisionMode.CompoundBoxes && b.collisionBounds != null && b.collisionBounds.Length > 0)
                {
                    foreach (var cb in b.collisionBounds)
                    {
                        float lx = cb.Center.x - pivot.x;
                        float lz = cb.Center.y - pivot.z;
                        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        part.name = $"{b.id}_Wing";
                        part.transform.SetParent(root.transform, false);
                        part.transform.localPosition = new Vector3(lx, b.heightM * 0.5f, lz);
                        part.transform.localScale = new Vector3(cb.Width, b.heightM, cb.Depth);
                        part.GetComponent<Renderer>().sharedMaterial = matGlass;
                        part.layer = bldgLayer;
                        part.isStatic = true;
                        var canopy = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        canopy.name = "FacadeBand";
                        canopy.transform.SetParent(root.transform, false);
                        canopy.transform.localPosition = new Vector3(lx, b.heightM * 0.52f, lz);
                        canopy.transform.localScale = new Vector3(cb.Width + 0.4f, 0.9f, cb.Depth + 0.4f);
                        canopy.GetComponent<Renderer>().sharedMaterial = matPodium;
                        DestroySafe(canopy.GetComponent<Collider>());
                    }
                    continue;
                }

                GameObject prefab = FindKitPrefab(b.modularKitId);
                float baseY = 0f;
                if (b.podiumHeightM >= 4f && b.heightM >= 24f)
                {
                    var pod = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pod.name = "Podium";
                    pod.transform.SetParent(root.transform, false);
                    pod.transform.localPosition = new Vector3(0f, b.podiumHeightM * 0.5f, 0f);
                    pod.transform.localScale = new Vector3(br.Width * 0.96f, b.podiumHeightM, br.Depth * 0.96f);
                    pod.GetComponent<Renderer>().sharedMaterial = matPodium;
                    pod.layer = bldgLayer;
                    pod.isStatic = true;
                    DestroySafe(pod.GetComponent<Collider>());
                    baseY = b.podiumHeightM;
                }

                if (prefab != null)
                {
                    var model = Instantiate(prefab, root.transform);
                    model.name = b.modularKitId;
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;
                    // Slightly inset footprint so sidewalk margins stay crisp
                    AssetGroundingUtility.FitFootprintHeightAndGround(
                        model, br.Width * 0.88f, Mathf.Max(4f, b.heightM - baseY), br.Depth * 0.88f, 2.50f + baseY);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                        model, _nightWindowMaterials, Color.white, 0f, trimSmallShadows: true, materialCache: sharedCache);
                }
                else
                {
                    BuildCleanModularFallback(root.transform, br.Width * 0.90f, b.heightM - baseY, br.Depth * 0.90f, baseY,
                        b.category == (int)BuildingCategory.Skyscraper ? matGlass : matPodium, matTrim, bldgLayer);
                }

                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, b.heightM * 0.5f, 0f);
                col.size = new Vector3(br.Width * 0.92f, b.heightM, br.Depth * 0.92f);
            }
        }

        private void BuildLandmarks(
            Transform parent, int bldgLayer,
            Material matPodium, Material matGlass, Material matTrim, Material matBeacon,
            Dictionary<Material, Material> sharedCache)
        {
            if (_manifest.landmarks == null || _manifest.landmarkFootprints == null) return;
            var fpMap = new Dictionary<string, BuildingFootprintDto>(StringComparer.Ordinal);
            foreach (var fp in _manifest.landmarkFootprints) fpMap[fp.id] = fp;

            foreach (var lm in _manifest.landmarks)
            {
                // In the 500x500m slice, build Novara Spire (inside chk_08_09)!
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

                GameObject spirePrefab = FindKitPrefab(lm.prefabKey) ?? FindKitPrefab("kit_glass_tower_a");
                if (spirePrefab != null)
                {
                    var inst = Instantiate(spirePrefab, root.transform);
                    inst.name = "NovaraSpireVisual";
                    AssetGroundingUtility.FitFootprintHeightAndGround(inst, br.Width * 0.92f, lm.heightM, br.Depth * 0.92f, lm.groundY);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                        inst, _nightWindowMaterials, Color.white, 0.25f, trimSmallShadows: false, materialCache: sharedCache);
                }
                else
                {
                    BuildCleanModularFallback(root.transform, br.Width * 0.85f, lm.heightM, br.Depth * 0.85f, 0f, matGlass, matBeacon, bldgLayer);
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
                PropKind kind = v.species == (int)VegetationSpecies.DatePalm ? PropKind.DatePalm
                    : v.species == (int)VegetationSpecies.ElmTree ? PropKind.ElmTree
                    : PropKind.OakTree;
                // Keep broadleaf trees cleanly proportional (5.0-5.4m), palms tall & elegant (9.2m)
                float h = kind == PropKind.DatePalm ? 9.2f : (kind == PropKind.ElmTree ? 5.2f : 5.0f);
                SpawnProp(kind, parent, new Vector3(v.posXYZ.x, v.posXYZ.y, v.posXYZ.z), v.rotYDeg, h * v.scale, sharedCache);
            }
        }

        private void BuildStreetLamps(List<Vec3Dto> lampPositions, Material matBulb, Dictionary<Material, Material> sharedCache)
        {
            if (lampPositions == null) return;
            int step = Mathf.Max(1, lampPositions.Count / 24); // Cap lamp count cleanly for Android
            for (int i = 0; i < lampPositions.Count; i += step)
            {
                Vec3Dto p = lampPositions[i];
                SpawnProp(PropKind.LampStreet, transform, new Vector3(p.x, p.y, p.z), 0f, 7.6f, sharedCache, true);
            }
        }

        private void BuildIntersectionSignalsAndRoundabout(Dictionary<Material, Material> sharedCache)
        {
            // 4-way traffic signals at (18, 100)
            var corners = new (float x, float z, float yaw)[]
            {
                (31f, 113f, 180f), (5f, 87f, 0f), (5f, 113f, 90f), (31f, 87f, 270f)
            };
            foreach (var (x, z, yaw) in corners)
                SpawnProp(PropKind.TrafficLight, transform, new Vector3(x, 2.65f, z), yaw, 5.8f, sharedCache);

            // Roundabout landscaped centerpiece palms at (200, 2.65, 100)
            SpawnProp(PropKind.DatePalm, transform, new Vector3(200f, 2.65f, 100f), 15f, 10.2f, sharedCache);
            SpawnProp(PropKind.PlanterRound, transform, new Vector3(196f, 2.65f, 98f), 0f, 0.9f, sharedCache);
            SpawnProp(PropKind.PlanterRound, transform, new Vector3(204f, 2.65f, 102f), 0f, 0.9f, sharedCache);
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

        private static void BuildCleanModularFallback(
            Transform parent, float w, float h, float d, float baseY,
            Material mainMat, Material accentMat, int layer)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "ModularBody";
            body.transform.SetParent(parent, false);
            body.transform.localPosition = new Vector3(0f, baseY + h * 0.5f, 0f);
            body.transform.localScale = new Vector3(w, h, d);
            body.GetComponent<Renderer>().sharedMaterial = mainMat;
            body.layer = layer;
            body.isStatic = true;
            DestroySafe(body.GetComponent<Collider>());

            int bands = Mathf.Clamp(Mathf.RoundToInt(h / 7f), 1, 6);
            for (int i = 1; i <= bands; i++)
            {
                float y = baseY + (h * i) / (bands + 1f);
                var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
                band.name = $"Band_{i}";
                band.transform.SetParent(parent, false);
                band.transform.localPosition = new Vector3(0f, y, 0f);
                band.transform.localScale = new Vector3(w + 0.35f, 0.55f, d + 0.35f);
                band.GetComponent<Renderer>().sharedMaterial = accentMat;
                band.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                DestroySafe(band.GetComponent<Collider>());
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
