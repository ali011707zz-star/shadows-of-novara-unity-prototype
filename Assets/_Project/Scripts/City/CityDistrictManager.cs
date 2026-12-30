using System;
using System.Collections.Generic;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;

namespace Novara.City
{
    public sealed class CityDistrictManager : MonoBehaviour
    {
        [Serializable]
        public sealed class PropPrefabEntry
        {
            public PropKind kind;
            public GameObject prefab;
        }

        [SerializeField] private List<PropPrefabEntry> propPrefabs = new List<PropPrefabEntry>();
        [SerializeField] private Texture2D groundAlbedo;
        [SerializeField] private Texture2D groundNormal;
        [SerializeField] private Texture2D plazaAlbedo;
        [SerializeField] private Texture2D plazaNormal;
        [SerializeField] private Texture2D grassAlbedo;
        [SerializeField] private Texture2D grassNormal;

        private readonly List<Transform> _streetLampPositions = new List<Transform>();
        private readonly List<GameObject> _trafficLightRoots = new List<GameObject>();
        private readonly List<Material> _lampBulbMaterials = new List<Material>();

        public IReadOnlyList<Transform> StreetLampPositions => _streetLampPositions;
        public IReadOnlyList<GameObject> TrafficLightRoots => _trafficLightRoots;
        public IReadOnlyList<Material> LampBulbMaterials => _lampBulbMaterials;

        public void SetPropEntries(List<PropPrefabEntry> entries) => propPrefabs = entries;

        public void Generate(CityLayoutData layout, Dictionary<Material, Material> materialCache = null)
        {
            Clear();
            var sharedCache = materialCache ?? new Dictionary<Material, Material>();
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;

            // 1. Textured urban limestone ground skirt (1,600 x 1,600m — warm balanced sandstone, never blown out)
            BuildGroundPlate("NovaraGroundBase", new Vector3(-80f, 0f, 0f), 1240f, 1560f, -0.02f,
                AssetGroundingUtility.CreateUrpLitMaterial("Mat_DesertGround", new Color(0.62f, 0.57f, 0.49f), 0.10f, 0f,
                    groundAlbedo, groundNormal, new Vector2(96f, 118f)),
                groundLayer);

            // 2. East Waterfront: Golden Sandy Beach + Glossy Reflective Turquoise Arabian Sea
            BuildGroundPlate("CornicheBeachSand",
                new Vector3(layout.BeachRect.CenterX, 0f, layout.BeachRect.CenterZ),
                layout.BeachRect.SizeX, layout.BeachRect.SizeZ, -0.01f,
                AssetGroundingUtility.CreateUrpLitMaterial("Mat_BeachSand", new Color(0.76f, 0.67f, 0.50f), 0.12f, 0f,
                    groundAlbedo, groundNormal, new Vector2(8f, 90f)),
                groundLayer);

            BuildGroundPlate("ArabianSeaWater",
                new Vector3(layout.SeaRect.CenterX, 0f, layout.SeaRect.CenterZ),
                layout.SeaRect.SizeX, layout.SeaRect.SizeZ, -0.08f,
                AssetGroundingUtility.CreateUrpLitMaterial("Mat_ArabianSea", new Color(0.08f, 0.46f, 0.62f), 0.94f, 0.18f),
                groundLayer);

            // 3. Public Plaza hexagonal stone surface
            BuildGroundPlate("PublicPlazaFloor",
                new Vector3(layout.PlazaRect.CenterX, 0f, layout.PlazaRect.CenterZ),
                layout.PlazaRect.SizeX, layout.PlazaRect.SizeZ, 0.145f,
                AssetGroundingUtility.CreateUrpLitMaterial("Mat_PlazaStone", new Color(0.76f, 0.72f, 0.65f), 0.24f, 0f,
                    plazaAlbedo, plazaNormal, new Vector2(12f, 10f)),
                groundLayer);

            // 4. Landscaped Green Parks across all districts
            Material grassMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_ParkGrass", new Color(0.32f, 0.50f, 0.26f), 0.08f, 0f,
                grassAlbedo, grassNormal, new Vector2(10f, 8f));
            for (int i = 0; i < layout.ParkRects.Count; i++)
            {
                RectXZ pk = layout.ParkRects[i];
                BuildGroundPlate($"CityParkLawn_{i}", new Vector3(pk.CenterX, 0f, pk.CenterZ),
                    pk.SizeX, pk.SizeZ, 0.055f, grassMat, groundLayer);
            }

            // 5. Roundabout landscaped green center islands
            for (int r = 0; r < layout.RoundaboutCenters.Count; r++)
            {
                Vec2 rc = layout.RoundaboutCenters[r];
                var lawn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                lawn.name = $"RoundaboutIslandGrass_{r}";
                lawn.transform.SetParent(transform, false);
                lawn.transform.position = new Vector3(rc.X, 0.16f, rc.Y);
                float dia = (CityLayoutData.RoundaboutRadius - CityLayoutData.RoundaboutRoadWidth * 0.5f - 1.4f) * 2f;
                lawn.transform.localScale = new Vector3(dia, 0.05f, dia);
                lawn.GetComponent<Renderer>().sharedMaterial = grassMat;
                lawn.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                DestroyImmediate(lawn.GetComponent<Collider>());
            }

            // 6. Residential parking bay asphalt & stall stripes
            BuildParkingLot(layout);

            // 7. Spawn sector-grouped street props, fountains, palms, lamps & traffic signals
            Material lampBulbMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_StreetLampBulb", new Color(1.0f, 0.92f, 0.72f), 0.4f, 0f);
            _lampBulbMaterials.Add(lampBulbMat);

            var propSectors = new Dictionary<SectorCoord, Transform>();

            foreach (var prop in layout.Props)
            {
                SectorCoord sc = CityLayoutData.WorldToSector(prop.Position.X, prop.Position.Z);
                if (!propSectors.TryGetValue(sc, out Transform secParent))
                {
                    var secGo = new GameObject($"PropSector_{sc.X}_{sc.Z}");
                    secGo.transform.SetParent(transform, false);
                    secParent = secGo.transform;
                    propSectors[sc] = secParent;
                }

                GameObject prefab = FindPropPrefab(prop.Kind);
                var holder = new GameObject($"Prop_{prop.Kind}");
                holder.transform.SetParent(secParent, false);
                holder.transform.position = new Vector3(prop.Position.X, prop.Position.Y, prop.Position.Z);
                holder.transform.rotation = Quaternion.Euler(0f, prop.RotationYDeg, 0f);

                if (prefab != null)
                {
                    var inst = Instantiate(prefab, holder.transform);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.identity;
                    AssetGroundingUtility.FitHeightAndGround(inst, prop.TargetHeight, prop.Position.Y);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                        inst, _lampBulbMaterials, Color.white, 0f, trimSmallShadows: true, materialCache: sharedCache);
                }
                else
                {
                    BuildMinimalPropFallback(holder.transform, prop, lampBulbMat);
                }

                if (prop.Kind == PropKind.LampStreet || prop.Kind == PropKind.LampClassic)
                {
                    var anchor = new GameObject("LampLightAnchor").transform;
                    anchor.SetParent(holder.transform, false);
                    anchor.localPosition = new Vector3(0f, prop.TargetHeight - 0.35f, 0f);
                    _streetLampPositions.Add(anchor);
                }
                else if (prop.Kind == PropKind.TrafficLight)
                {
                    holder.tag = "TrafficLight";
                    _trafficLightRoots.Add(holder);
                }
                else if (prop.Kind == PropKind.Fountain)
                {
                    AddWaterDisc(holder.transform, 2.3f, 0.45f);
                }
            }
        }

        private void Clear()
        {
            _streetLampPositions.Clear();
            _trafficLightRoots.Clear();
            _lampBulbMaterials.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        private GameObject FindPropPrefab(PropKind kind)
        {
            for (int i = 0; i < propPrefabs.Count; i++)
            {
                if (propPrefabs[i] != null && propPrefabs[i].kind == kind && propPrefabs[i].prefab != null)
                    return propPrefabs[i].prefab;
            }
            return null;
        }

        private void BuildGroundPlate(string name, Vector3 center, float w, float d, float topY, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(center.x, topY - 0.05f, center.z);
            go.transform.localScale = new Vector3(w, 0.10f, d);
            go.layer = layer;
            go.isStatic = true;
            var mr = go.GetComponent<Renderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        private void BuildParkingLot(CityLayoutData layout)
        {
            var padMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_ParkingPad", new Color(0.22f, 0.23f, 0.25f), 0.18f, 0f);
            var stripeMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_ParkingStripe", new Color(0.95f, 0.94f, 0.88f), 0.1f, 0f);

            RectXZ r = layout.ResidentialParkingRect;
            BuildGroundPlate("ResidentialParkingPad", new Vector3(r.CenterX, 0f, r.CenterZ), r.SizeX, r.SizeZ, 0.024f, padMat, 0);

            foreach (var bay in layout.ParkingBays)
            {
                var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.name = "ParkingLine";
                line.transform.SetParent(transform, false);
                line.transform.position = new Vector3(bay.X + 1.8f, 0.032f, bay.Y);
                line.transform.localScale = new Vector3(0.12f, 0.01f, 5.4f);
                line.GetComponent<Renderer>().sharedMaterial = stripeMat;
                line.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                DestroyImmediate(line.GetComponent<Collider>());
            }
        }

        private void AddWaterDisc(Transform parent, float radius, float y)
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            water.name = "FountainWater";
            water.transform.SetParent(parent, false);
            water.transform.localPosition = new Vector3(0f, y, 0f);
            water.transform.localScale = new Vector3(radius * 2f, 0.08f, radius * 2f);
            water.GetComponent<Renderer>().sharedMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_PlazaWater", new Color(0.14f, 0.58f, 0.76f, 0.92f), 0.94f, 0.10f);
            DestroyImmediate(water.GetComponent<Collider>());
        }

        private static void BuildMinimalPropFallback(Transform parent, PropPlacement prop, Material bulbMat)
        {
            if (prop.Kind == PropKind.LampStreet || prop.Kind == PropKind.LampClassic)
            {
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.transform.SetParent(parent, false);
                pole.transform.localPosition = new Vector3(0f, prop.TargetHeight * 0.5f, 0f);
                pole.transform.localScale = new Vector3(0.18f, prop.TargetHeight * 0.5f, 0.18f);
                pole.GetComponent<Renderer>().sharedMaterial = AssetGroundingUtility.CreateUrpLitMaterial("Mat_Pole", new Color(0.2f, 0.22f, 0.25f), 0.4f, 0.6f);
                DestroyImmediate(pole.GetComponent<Collider>());

                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.transform.SetParent(parent, false);
                bulb.transform.localPosition = new Vector3(0f, prop.TargetHeight - 0.2f, 0f);
                bulb.transform.localScale = Vector3.one * 0.42f;
                bulb.GetComponent<Renderer>().sharedMaterial = bulbMat;
                bulb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                DestroyImmediate(bulb.GetComponent<Collider>());
            }
        }
    }
}
