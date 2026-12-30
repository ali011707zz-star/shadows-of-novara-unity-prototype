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
        /// Fits a building inside (targetWidth, targetHeight, targetDepth) and grounds its lowest vertex cleanly at groundY.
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

        /// <summary>
        /// Converts glTFast ShaderGraph (or missing/stripped) materials to pure URP/Lit so meshes ALWAYS render
        /// reliably on Android Vulkan/GLES3 without ShaderGraph stripping, while enabling GPU instancing.
        /// </summary>
        public static void EnableGpuInstancingAndCollectEmissives(
            GameObject root,
            List<Material> windowMaterials,
            Color tint,
            float windowEmissionBoost,
            bool trimSmallShadows,
            Dictionary<Material, Material> materialCache = null)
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

            bool applyTint = tint != Color.white;
            foreach (var r in renderers)
            {
                if (trimSmallShadows && mainCaster != null && r != mainCaster)
                    r.shadowCastingMode = ShadowCastingMode.Off;

                var mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    if (src == null)
                    {
                        mats[m] = CreateUrpLitMaterial("Mat_Fallback", applyTint ? tint : new Color(0.75f, 0.75f, 0.78f));
                        changed = true;
                        continue;
                    }

                    Material mat = ConvertMaterialToUrpLitIfNeeded(src, materialCache);
                    if (mat != src)
                    {
                        mats[m] = mat;
                        changed = true;
                    }
                    mat.enableInstancing = true;

                    // Only tint uncached standalone materials so shared GLB materials never darken repeatedly
                    if (applyTint && materialCache == null && mat.HasProperty("_BaseColor"))
                    {
                        Color cur = mat.GetColor("_BaseColor");
                        mat.SetColor("_BaseColor", cur * Color.Lerp(Color.white, tint, 0.20f));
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
                if (changed) r.sharedMaterials = mats;
            }
        }

        public static Material ConvertMaterialToUrpLitIfNeeded(Material src, Dictionary<Material, Material> cache)
        {
            if (src == null) return CreateUrpLitMaterial("Mat_Fallback", Color.white);
            if (src.shader != null && src.shader.name == "Universal Render Pipeline/Lit")
                return src;

            if (cache != null && cache.TryGetValue(src, out Material cached) && cached != null)
                return cached;

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                urpLit = Shader.Find("Standard");
            if (urpLit == null)
                return src;

            var dst = new Material(urpLit)
            {
                name = string.IsNullOrEmpty(src.name) ? "Mat_GLB_URP" : src.name + "_URP",
                enableInstancing = true
            };

            // Albedo color: support both glTFast (baseColorFactor) and URP/Standard (_BaseColor / _Color)
            Color baseCol = Color.white;
            if (src.HasProperty("baseColorFactor")) baseCol = ToColor(src.GetVector("baseColorFactor"));
            else if (src.HasProperty("_BaseColor")) baseCol = src.GetColor("_BaseColor");
            else if (src.HasProperty("_Color")) baseCol = src.GetColor("_Color");
            baseCol.a = 1f;
            if (dst.HasProperty("_BaseColor")) dst.SetColor("_BaseColor", baseCol);

            // Albedo texture
            Texture baseTex = GetFirstTexture(src, "baseColorTexture", "_BaseMap", "_MainTex");
            if (baseTex != null && dst.HasProperty("_BaseMap"))
                dst.SetTexture("_BaseMap", baseTex);

            // Normal map
            Texture norTex = GetFirstTexture(src, "normalTexture", "_BumpMap");
            if (norTex != null && dst.HasProperty("_BumpMap"))
            {
                dst.SetTexture("_BumpMap", norTex);
                dst.EnableKeyword("_NORMALMAP");
            }

            // Metallic & smoothness (glTF stores roughnessFactor = 1 - smoothness)
            float metallic = 0f;
            if (src.HasProperty("metallicFactor")) metallic = src.GetFloat("metallicFactor");
            else if (src.HasProperty("_Metallic")) metallic = src.GetFloat("_Metallic");
            if (dst.HasProperty("_Metallic")) dst.SetFloat("_Metallic", Mathf.Clamp01(metallic));

            float smooth = 0.25f;
            if (src.HasProperty("roughnessFactor")) smooth = 1f - Mathf.Clamp01(src.GetFloat("roughnessFactor"));
            else if (src.HasProperty("_Smoothness")) smooth = Mathf.Clamp01(src.GetFloat("_Smoothness"));
            if (dst.HasProperty("_Smoothness")) dst.SetFloat("_Smoothness", smooth);

            // Emissive
            Texture emTex = GetFirstTexture(src, "emissiveTexture", "_EmissionMap");
            Color emCol = Color.black;
            if (src.HasProperty("emissiveFactor")) emCol = ToColor(src.GetVector("emissiveFactor"));
            else if (src.HasProperty("_EmissionColor")) emCol = src.GetColor("_EmissionColor");
            if ((emTex != null || emCol.r + emCol.g + emCol.b > 0.02f) && dst.HasProperty("_EmissionColor"))
            {
                dst.EnableKeyword("_EMISSION");
                dst.SetColor("_EmissionColor", emCol);
                if (emTex != null && dst.HasProperty("_EmissionMap"))
                    dst.SetTexture("_EmissionMap", emTex);
            }

            // Two-sided foliage/glass & safe cutout handling
            string lower = dst.name.ToLowerInvariant();
            bool isFoliage = lower.Contains("leaf") || lower.Contains("palm") || lower.Contains("foliage") || lower.Contains("tree");
            bool isCutout = src.IsKeywordEnabled("_ALPHATEST_ON") || src.renderQueue == 2450 || isFoliage;
            if (isFoliage || lower.Contains("glass"))
            {
                if (dst.HasProperty("_Cull")) dst.SetFloat("_Cull", 0f);
            }
            if (isCutout && src.IsKeywordEnabled("_ALPHATEST_ON"))
            {
                if (dst.HasProperty("_AlphaClip")) dst.SetFloat("_AlphaClip", 1f);
                if (dst.HasProperty("_Cutoff")) dst.SetFloat("_Cutoff", 0.45f);
                dst.EnableKeyword("_ALPHATEST_ON");
                dst.renderQueue = 2450;
            }

            if (cache != null) cache[src] = dst;
            return dst;
        }

        private static Texture GetFirstTexture(Material mat, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (mat.HasProperty(names[i]))
                {
                    Texture t = mat.GetTexture(names[i]);
                    if (t != null) return t;
                }
            }
            return null;
        }

        private static Color ToColor(Vector4 v) => new Color(v.x, v.y, v.z, v.w <= 0f ? 1f : v.w);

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

        /// <summary>
        /// Replaces raw untextured grey mannequin materials on player_ual1 with stylized URP/Lit
        /// outfit materials (navy jacket, charcoal trousers, warm skin tone) so the protagonist looks finished.
        /// </summary>
        public static void ApplyStyledPlayerOutfit(GameObject playerVisual)
        {
            if (playerVisual == null) return;
            var jacketMat = CreateUrpLitMaterial("Mat_Player_Jacket", new Color(0.11f, 0.21f, 0.36f), 0.30f, 0.08f);
            var pantsMat = CreateUrpLitMaterial("Mat_Player_Pants", new Color(0.16f, 0.17f, 0.20f), 0.18f, 0.04f);
            var accentMat = CreateUrpLitMaterial("Mat_Player_Accent", new Color(0.78f, 0.56f, 0.38f), 0.26f, 0.0f);
            var renderers = playerVisual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material cur = mats[m];
                    bool hasTex = cur != null && cur.HasProperty("_BaseMap") && cur.GetTexture("_BaseMap") != null;
                    if (hasTex) continue;

                    string lower = (cur != null ? cur.name : r.name).ToLowerInvariant();
                    if (lower.Contains("skin") || lower.Contains("head") || lower.Contains("face") || lower.Contains("hand"))
                        mats[m] = accentMat;
                    else if (lower.Contains("leg") || lower.Contains("pant") || lower.Contains("boot") || lower.Contains("shoe") || m == 1)
                        mats[m] = pantsMat;
                    else
                        mats[m] = jacketMat;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <summary>
        /// Enhances hero vehicle URP/Lit materials with automotive metallic clearcoat and reflective dark glass.
        /// </summary>
        public static void EnhanceHeroVehicleMaterials(GameObject vehicleVisual)
        {
            if (vehicleVisual == null) return;
            var renderers = vehicleVisual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null) continue;
                    string lower = mat.name.ToLowerInvariant();
                    if (lower.Contains("glass") || lower.Contains("window") || lower.Contains("windshield"))
                    {
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.10f, 0.16f, 0.24f, 1f));
                        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.94f);
                        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.25f);
                    }
                    else if (lower.Contains("tire") || lower.Contains("rubber") || lower.Contains("wheel"))
                    {
                        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.18f);
                    }
                    else if (lower.Contains("chrome") || lower.Contains("rim") || lower.Contains("metal"))
                    {
                        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.88f);
                        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.85f);
                    }
                    else if (!lower.Contains("interior") && !lower.Contains("seat") && !lower.Contains("light"))
                    {
                        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", Mathf.Max(mat.GetFloat("_Smoothness"), 0.86f));
                        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", Mathf.Max(mat.GetFloat("_Metallic"), 0.62f));
                    }
                }
            }
        }

    }
}
