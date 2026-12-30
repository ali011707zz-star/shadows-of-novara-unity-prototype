using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Novara.Core
{
    public static class AssetGroundingUtility
    {
        public static Bounds CalculateWorldBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(root.transform.position, Vector3.one);

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            return b;
        }

        /// <summary>
        /// Scales root uniformly so its vertical height matches targetHeightMeters and sits flush on groundY.
        /// Essential because source GLBs use heterogeneous authoring scales (0.05x props, 247m towers, -1m tree pivots).
        /// </summary>
        public static Bounds FitHeightAndGround(GameObject root, float targetHeightMeters, float groundY)
        {
            root.transform.localScale = Vector3.one;
            Bounds raw = CalculateWorldBounds(root);
            float h = Mathf.Max(raw.size.y, 0.001f);
            float s = Mathf.Max(0.01f, targetHeightMeters / h);
            root.transform.localScale = new Vector3(s, s, s);

            Bounds scaled = CalculateWorldBounds(root);
            Vector3 p = root.transform.position;
            p.y += (groundY - scaled.min.y);
            root.transform.position = p;
            return CalculateWorldBounds(root);
        }

        /// <summary>
        /// Fits a building inside (targetWidth, targetHeight, targetDepth) while preserving aspect ratio
        /// within safe bounds and grounding its lowest vertex cleanly at groundY.
        /// </summary>
        public static Bounds FitFootprintHeightAndGround(GameObject root, float targetW, float targetH, float targetD, float groundY)
        {
            root.transform.localScale = Vector3.one;
            Bounds raw = CalculateWorldBounds(root);
            float sx = targetW / Mathf.Max(raw.size.x, 0.01f);
            float sy = targetH / Mathf.Max(raw.size.y, 0.01f);
            float sz = targetD / Mathf.Max(raw.size.z, 0.01f);
            root.transform.localScale = new Vector3(sx, sy, sz);

            Bounds scaled = CalculateWorldBounds(root);
            Vector3 p = root.transform.position;
            p.x += (root.transform.position.x - scaled.center.x);
            p.z += (root.transform.position.z - scaled.center.z);
            p.y += (groundY - scaled.min.y);
            root.transform.position = p;
            return CalculateWorldBounds(root);
        }

        public static void EnableGpuInstancingAndCollectEmissives(GameObject root, List<Material> windowMaterials,
            Color tint, float windowEmissionBoost, bool trimSmallShadows)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            float maxVol = 0f;
            Renderer mainCaster = null;
            for (int i = 0; i < renderers.Length; i++)
            {
                Vector3 sz = renderers[i].bounds.size;
                float vol = sz.x * sz.y * sz.z;
                if (vol > maxVol) { maxVol = vol; mainCaster = renderers[i]; }
            }

            foreach (var r in renderers)
            {
                if (trimSmallShadows && mainCaster != null && r != mainCaster)
                    r.shadowCastingMode = ShadowCastingMode.Off;

                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null) continue;
                    mat.enableInstancing = true;

                    if (mat.HasProperty("_BaseColor"))
                    {
                        Color cur = mat.GetColor("_BaseColor");
                        mat.SetColor("_BaseColor", cur * Color.Lerp(Color.white, tint, 0.25f));
                    }

                    string lower = mat.name.ToLowerInvariant();
                    if (windowMaterials != null && (lower.Contains("glass") || lower.Contains("window") || lower.Contains("emit") || lower.Contains("lamp")))
                    {
                        if (!windowMaterials.Contains(mat))
                            windowMaterials.Add(mat);
                        if (windowEmissionBoost > 0f && mat.HasProperty("_EmissionColor"))
                        {
                            mat.EnableKeyword("_EMISSION");
                            mat.SetColor("_EmissionColor", new Color(0.95f, 0.86f, 0.68f) * windowEmissionBoost);
                        }
                    }
                }
            }
        }

        public static Material CreateUrpLitMaterial(string name, Color baseColor, float smoothness = 0.25f, float metallic = 0f,
            Texture2D albedo = null, Texture2D normalMap = null, Vector2? tiling = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = name, enableInstancing = true };

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);

            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                else if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            }
            if (normalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (tiling.HasValue)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
                if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", tiling.Value);
            }
            return mat;
        }
    }
}
