using System.Collections.Generic;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;

namespace Novara.City
{
    public sealed class BuildingGenerator : MonoBehaviour
    {
        [System.Serializable]
        public sealed class ArchetypePrefabEntry
        {
            public BuildingArchetype archetype;
            public GameObject prefab;
        }

        [SerializeField] private List<ArchetypePrefabEntry> archetypePrefabs = new List<ArchetypePrefabEntry>();

        [SerializeField] private List<Material> _nightWindowMaterials = new List<Material>();
        private readonly List<GameObject> _spawnedBuildings = new List<GameObject>();

        public IReadOnlyList<Material> NightWindowMaterials
        {
            get
            {
                if (_nightWindowMaterials.Count == 0 && transform.childCount > 0)
                    RehydrateMaterialsFromChildren();
                return _nightWindowMaterials;
            }
        }
        public IReadOnlyList<GameObject> SpawnedBuildings => _spawnedBuildings;

        public void SetPrefabEntries(List<ArchetypePrefabEntry> entries)
        {
            archetypePrefabs = entries ?? new List<ArchetypePrefabEntry>();
        }

        private void RehydrateMaterialsFromChildren()
        {
            _nightWindowMaterials.Clear();
            var renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    var mat = mats[m];
                    if (mat == null) continue;
                    string lower = mat.name.ToLowerInvariant();
                    if ((lower.Contains("glass") || lower.Contains("window") || lower.Contains("emit") || lower.Contains("lamp") || lower.Contains("beacon"))
                        && !_nightWindowMaterials.Contains(mat))
                    {
                        _nightWindowMaterials.Add(mat);
                    }
                }
            }
        }

        public void Generate(CityLayoutData layout, Dictionary<Material, Material> materialCache = null)
        {
            Clear();
            transform.gameObject.isStatic = true;
            var sharedCache = materialCache ?? new Dictionary<Material, Material>();
            int bldgLayer = LayerMask.NameToLayer("Building");
            if (bldgLayer < 0) bldgLayer = 0;

            Material podiumMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Novara_PodiumStone", new Color(0.84f, 0.80f, 0.72f), 0.25f, 0.05f);
            Material trimMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Novara_RoofMetal", new Color(0.28f, 0.31f, 0.35f), 0.45f, 0.70f);
            Material canopyGlassMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Novara_CanopyGlass", new Color(0.32f, 0.52f, 0.68f), 0.88f, 0.15f);
            Material beaconMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_Novara_Beacon", new Color(0.98f, 0.82f, 0.52f), 0.6f, 0f);
            _nightWindowMaterials.Add(beaconMat);

            foreach (var spec in layout.Buildings)
            {
                var root = new GameObject(spec.Id);
                root.transform.SetParent(transform, false);
                root.transform.position = new Vector3(spec.Position.X, spec.Position.Y, spec.Position.Z);
                root.transform.rotation = Quaternion.Euler(0f, spec.RotationYDeg, 0f);
                root.layer = bldgLayer;
                root.isStatic = true;

                GameObject prefab = FindPrefab(spec.Archetype);
                float baseY = 0f;
                if (spec.HasPodium)
                {
                    AddPodiumAndCanopy(root.transform, spec.TargetWidth + 1.4f, spec.TargetDepth + 1.4f, 3.6f,
                        podiumMat, canopyGlassMat, bldgLayer);
                    baseY = 3.6f;
                }

                float roofY = spec.TargetHeight;
                if (prefab != null)
                {
                    var model = Instantiate(prefab, root.transform);
                    model.name = spec.Archetype.ToString();
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;
                    Bounds fitBounds = AssetGroundingUtility.FitFootprintHeightAndGround(
                        model, spec.TargetWidth, spec.TargetHeight - baseY, spec.TargetDepth, baseY);
                    roofY = Mathf.Max(baseY + 2f, fitBounds.max.y - root.transform.position.y);

                    var tint = new Color(spec.AccentTint.R, spec.AccentTint.G, spec.AccentTint.B);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(
                        model, _nightWindowMaterials, tint, 0f, trimSmallShadows: false, materialCache: sharedCache);
                }
                else
                {
                    BuildSteppedArchitecturalFallback(root.transform, spec, baseY, podiumMat, canopyGlassMat, trimMat, bldgLayer);
                }

                if (prefab == null && spec.HasRooftopEquipment)
                    AddRooftopDetails(root.transform, spec.TargetWidth, spec.TargetDepth, roofY, trimMat, beaconMat);

                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, roofY * 0.5f, 0f);
                col.size = new Vector3(spec.TargetWidth * 0.94f, roofY, spec.TargetDepth * 0.94f);
                _spawnedBuildings.Add(root);
            }
        }

        private void Clear()
        {
            _nightWindowMaterials.Clear();
            _spawnedBuildings.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        private GameObject FindPrefab(BuildingArchetype archetype)
        {
            for (int i = 0; i < archetypePrefabs.Count; i++)
            {
                if (archetypePrefabs[i] != null && archetypePrefabs[i].archetype == archetype && archetypePrefabs[i].prefab != null)
                    return archetypePrefabs[i].prefab;
            }
            return null;
        }

        private static void AddPodiumAndCanopy(Transform parent, float w, float d, float h,
            Material stoneMat, Material glassMat, int layer)
        {
            var podium = GameObject.CreatePrimitive(PrimitiveType.Cube);
            podium.name = "PodiumBase";
            podium.transform.SetParent(parent, false);
            podium.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
            podium.transform.localScale = new Vector3(w, h, d);
            podium.GetComponent<Renderer>().sharedMaterial = stoneMat;
            podium.layer = layer;
            Object.DestroyImmediate(podium.GetComponent<Collider>());

            var canopy = GameObject.CreatePrimitive(PrimitiveType.Cube);
            canopy.name = "EntranceCanopy";
            canopy.transform.SetParent(parent, false);
            canopy.transform.localPosition = new Vector3(0f, h - 0.35f, -d * 0.5f - 1.2f);
            canopy.transform.localScale = new Vector3(w * 0.45f, 0.22f, 2.5f);
            canopy.GetComponent<Renderer>().sharedMaterial = glassMat;
            canopy.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(canopy.GetComponent<Collider>());
        }

        private static void AddRooftopDetails(Transform parent, float w, float d, float roofY,
            Material metalMat, Material beaconMat)
        {
            var hvac = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hvac.name = "RoofMechanicalPenthouse";
            hvac.transform.SetParent(parent, false);
            hvac.transform.localPosition = new Vector3(0f, roofY + 1.0f, 0f);
            hvac.transform.localScale = new Vector3(w * 0.34f, 2.0f, d * 0.34f);
            hvac.GetComponent<Renderer>().sharedMaterial = metalMat;
            Object.DestroyImmediate(hvac.GetComponent<Collider>());

            var beacon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beacon.name = "CrownLightBand";
            beacon.transform.SetParent(parent, false);
            beacon.transform.localPosition = new Vector3(0f, roofY - 0.15f, 0f);
            beacon.transform.localScale = new Vector3(w * 0.72f, 0.42f, d * 0.72f);
            beacon.GetComponent<Renderer>().sharedMaterial = beaconMat;
            beacon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(beacon.GetComponent<Collider>());
        }

        private void BuildSteppedArchitecturalFallback(Transform parent, BuildingPlacement spec,
            float baseY, Material stoneMat, Material glassMat, Material trimMat, int layer)
        {
            float remainH = Mathf.Max(4f, spec.TargetHeight - baseY);
            int tiers = spec.IsHeroLandmark ? 3 : 2;
            float y = baseY;
            for (int t = 0; t < tiers; t++)
            {
                float frac = t == 0 ? 0.52f : (t == 1 ? 0.32f : 0.16f);
                if (tiers == 2 && t == 1) frac = 0.48f;
                float th = remainH * frac;
                float shrink = 1f - t * 0.22f;

                var tier = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tier.name = $"Tier_{t}";
                tier.transform.SetParent(parent, false);
                tier.transform.localPosition = new Vector3(0f, y + th * 0.5f, 0f);
                tier.transform.localScale = new Vector3(spec.TargetWidth * shrink, th, spec.TargetDepth * shrink);
                tier.GetComponent<Renderer>().sharedMaterial = (t % 2 == 0) ? glassMat : stoneMat;
                tier.layer = layer;
                Object.DestroyImmediate(tier.GetComponent<Collider>());

                var ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ledge.name = $"Cornice_{t}";
                ledge.transform.SetParent(parent, false);
                ledge.transform.localPosition = new Vector3(0f, y + th, 0f);
                ledge.transform.localScale = new Vector3(spec.TargetWidth * shrink + 0.5f, 0.35f, spec.TargetDepth * shrink + 0.5f);
                ledge.GetComponent<Renderer>().sharedMaterial = trimMat;
                Object.DestroyImmediate(ledge.GetComponent<Collider>());

                y += th;
            }
        }
    }
}
