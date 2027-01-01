using System.Collections.Generic;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;

namespace Novara.City
{
    public sealed class CityDistrictManager : MonoBehaviour
    {
        [System.Serializable]
        public sealed class PropPrefabEntry
        {
            public PropKind kind;
            public GameObject prefab;
        }

        [SerializeField] private List<PropPrefabEntry> propPrefabs = new List<PropPrefabEntry>();
        [SerializeField] private Texture2D groundAlbedo;
        [SerializeField] private Texture2D plazaAlbedo;
        [SerializeField] private Texture2D grassAlbedo;

        [SerializeField] private List<Transform> _streetLampPositions = new List<Transform>();
        private readonly List<GameObject> _trafficLightRoots = new List<GameObject>();
        [SerializeField] private List<Material> _lampBulbMaterials = new List<Material>();

        public IReadOnlyList<Transform> StreetLampPositions
        {
            get
            {
                if (_streetLampPositions.Count == 0 && transform.childCount > 0)
                    RehydrateFromChildren();
                return _streetLampPositions;
            }
        }
        public IReadOnlyList<GameObject> TrafficLightRoots => _trafficLightRoots;
        public IReadOnlyList<Material> LampBulbMaterials
        {
            get
            {
                if (_lampBulbMaterials.Count == 0 && transform.childCount > 0)
                    RehydrateFromChildren();
                return _lampBulbMaterials;
            }
        }

        private void RehydrateFromChildren()
        {
            _streetLampPositions.Clear();
            _lampBulbMaterials.Clear();
            var allTransforms = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i].name == "LampLightAnchor")
                    _streetLampPositions.Add(allTransforms[i]);
            }
            var renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    var mat = mats[m];
                    if (mat == null) continue;
                    string lower = mat.name.ToLowerInvariant();
                    if ((lower.Contains("lamp") || lower.Contains("bulb") || lower.Contains("emit")) && !_lampBulbMaterials.Contains(mat))
                        _lampBulbMaterials.Add(mat);
                }
            }
        }

        public void SetPropEntries(List<PropPrefabEntry> entries)
        {
            propPrefabs = entries ?? new List<PropPrefabEntry>();
        }

        public void Generate(CityLayoutData layout, Dictionary<Material, Material> materialCache = null)
        {
            Clear();
            gameObject.isStatic = true;
            var sharedCache = materialCache ?? new Dictionary<Material, Material>();
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;

            // Desert limestone ground skirt (150x150m playable + outer apron to horizon)
            BuildGroundPlate("NovaraGroundBase", Vector3.zero, 260f, 260f, -0.02f,
                AssetGroundingUtility.CreateUrpLitMaterial("Mat_DesertGround",
                    groundAlbedo != null ? new Color(0.96f, 0.93f, 0.87f) : new Color(0.76f, 0.70f, 0.60f),
                    0.08f, 0f, groundAlbedo, null, new Vector2(26f, 26f)),
                groundLayer);

            // Public Plaza hexagonal stone surface
            BuildGroundPlate("PublicPlazaFloor",
                new Vector3(layout.PlazaRect.CenterX, 0f, layout.PlazaRect.CenterZ),
                layout.PlazaRect.SizeX, layout.PlazaRect.SizeZ, 0.145f,
                AssetGroundingUtility.CreateUrpLitMaterial("Mat_PlazaStone",
                    plazaAlbedo != null ? Color.white : new Color(0.84f, 0.79f, 0.71f),
                    0.25f, 0f, plazaAlbedo, null, new Vector2(8f, 8f)),
                groundLayer);

            // Small landscaped lawn strips around plaza edges & residential
            BuildGroundPlate("ResidentialParkLawn", new Vector3(-34f, 0f, -15f), 14f, 9f, 0.05f,
                AssetGroundingUtility.CreateUrpLitMaterial("Mat_ParkGrass",
                    grassAlbedo != null ? new Color(0.92f, 0.98f, 0.90f) : new Color(0.28f, 0.45f, 0.24f),
                    0.08f, 0f, grassAlbedo, null, new Vector2(4f, 4f)),
                groundLayer);

            // Residential parking bay asphalt & stall stripes
            BuildParkingLot(layout);

            // Spawn curated street props, fountain, palms, lamps & traffic signals
            Material lampBulbMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_StreetLampBulb", new Color(1.0f, 0.92f, 0.72f), 0.4f, 0f);
            _lampBulbMaterials.Add(lampBulbMat);

            foreach (var prop in layout.Props)
            {
                GameObject prefab = FindPropPrefab(prop.Kind);
                var holder = new GameObject($"Prop_{prop.Kind}");
                holder.transform.SetParent(transform, false);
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
                    AddWaterDisc(holder.transform, 2.2f, 0.45f);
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
                line.transform.position = new Vector3(bay.X + 1.5f, 0.032f, bay.Y);
                line.transform.localScale = new Vector3(0.12f, 0.01f, 4.8f);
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
                "Mat_PlazaWater", new Color(0.18f, 0.62f, 0.78f, 0.88f), 0.92f, 0.05f);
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
