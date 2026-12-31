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

            string lower = dst.name.ToLowerInvariant();
            bool isOpaqueBuildingOrStdCar = lower.Contains("glasssilver") || lower.Contains("glassteal") || lower.Contains("shop_glass")
                || lower.Contains("tower") || lower.Contains("dome") || lower.Contains("marina") || lower.Contains("bldg");
            bool srcTransparent = !isOpaqueBuildingOrStdCar && (src.renderQueue >= 2900 || src.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")
                || (src.HasProperty("_Surface") && src.GetFloat("_Surface") > 0.5f));
            if (srcTransparent)
            {
                baseCol.a = Mathf.Clamp(baseCol.a > 0.01f && baseCol.a < 0.99f ? baseCol.a : 0.30f, 0.18f, 0.55f);
                if (dst.HasProperty("_Surface")) dst.SetFloat("_Surface", 1f);
                if (dst.HasProperty("_Blend")) dst.SetFloat("_Blend", 0f);
                if (dst.HasProperty("_ZWrite")) dst.SetFloat("_ZWrite", 0f);
                if (dst.HasProperty("_SrcBlend")) dst.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (dst.HasProperty("_DstBlend")) dst.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (dst.HasProperty("_Cull")) dst.SetFloat("_Cull", 0f);
                dst.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                dst.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                dst.renderQueue = (int)RenderQueue.Transparent;
                dst.SetOverrideTag("RenderType", "Transparent");
            }
            else
            {
                baseCol.a = 1f;
                if (dst.HasProperty("_Surface")) dst.SetFloat("_Surface", 0f);
                if (dst.HasProperty("_ZWrite")) dst.SetFloat("_ZWrite", 1f);
                dst.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                dst.renderQueue = (int)RenderQueue.Geometry;
                // Keep opaque skyscraper/vehicle glass richly reflective
                if (lower.Contains("glass"))
                {
                    if (dst.HasProperty("_Smoothness")) dst.SetFloat("_Smoothness", 0.86f);
                    if (dst.HasProperty("_Metallic")) dst.SetFloat("_Metallic", 0.32f);
                }
            }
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

            // Two-sided foliage & safe cutout handling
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
            Texture2D albedo = null, Texture2D normalMap = null, Vector2? tiling = null, Texture2D emissionMap = null)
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
            if (emissionMap != null && mat.HasProperty("_EmissionMap"))
            {
                mat.SetTexture("_EmissionMap", emissionMap);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }
            if (tiling.HasValue)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
                if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", tiling.Value);
                if (emissionMap != null && mat.HasProperty("_EmissionMap")) mat.SetTextureScale("_EmissionMap", tiling.Value);
            }
            return mat;
        }

        private static Material _sharedContactShadowMat;
        private static Texture2D _sharedContactShadowTex;

        public static GameObject AttachContactShadow(Transform parent, Texture2D shadowTex, float widthM, float lengthM, float localY = 0.03f)
        {
            if (parent == null || shadowTex == null) return null;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ContactShadow";
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, localY, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(widthM, lengthM, 1f);
            var col = quad.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            var mr = quad.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (_sharedContactShadowMat == null || _sharedContactShadowTex != shadowTex)
            {
                Shader unlit = Shader.Find("Sprites/Default");
                if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
                _sharedContactShadowMat = new Material(unlit) { name = "Mat_ContactShadow", enableInstancing = true };
                if (_sharedContactShadowMat.HasProperty("_MainTex")) _sharedContactShadowMat.SetTexture("_MainTex", shadowTex);
                if (_sharedContactShadowMat.HasProperty("_BaseMap")) _sharedContactShadowMat.SetTexture("_BaseMap", shadowTex);
                if (_sharedContactShadowMat.HasProperty("_Color")) _sharedContactShadowMat.SetColor("_Color", new Color(1f, 1f, 1f, 0.85f));
                _sharedContactShadowTex = shadowTex;
            }
            mr.sharedMaterial = _sharedContactShadowMat;
            return quad;
        }
    }
}
