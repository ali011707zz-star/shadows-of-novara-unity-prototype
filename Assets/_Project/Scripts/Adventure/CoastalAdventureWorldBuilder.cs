using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Novara.Core;

namespace Novara.Adventure
{
    /// <summary>
    /// Builds the cohesive BotW-inspired Mediterranean coastal adventure world ("Port Novara").
    /// Uses 5 custom mobile-safe URP HLSL shaders (zero _CameraDepthTexture, SRP Batcher clean):
    ///   - CoastalSky: drifting cumulus clouds, stars, sun/moon discs
    ///   - CoastalWater: Gerstner waves, shore-depth gradient, animated caustics & double surf foam
    ///   - CoastalTerrain: wet sand -> beach -> emerald meadow -> stratified cliff -> cobble paths
    ///   - StylizedArchitecture: batched 38-house town + landmarks + piers + bridge + lanterns (1 Draw Call!)
    ///   - CoastalVegetation: batched ~220 wind-swaying cypresses/pines/palms/bougainvillea/grass (1 Draw Call!)
    /// Total runtime draw calls stay ~12–18 for silky 30–60 FPS on Helio G99 / Mali-G57 MC2.
    /// </summary>
    public sealed class CoastalAdventureWorldBuilder : MonoBehaviour
    {
        private sealed class MeshBuilder
        {
            public readonly List<Vector3> Verts = new List<Vector3>(16384);
            public readonly List<Vector3> Norms = new List<Vector3>(16384);
            public readonly List<Vector2> Uvs = new List<Vector2>(16384);
            public readonly List<Color> Cols = new List<Color>(16384);
            public readonly List<int> Tris = new List<int>(24576);

            public void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector3 desiredNrm,
                Vector2 ua, Vector2 ub, Vector2 uc, Color col)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(n, desiredNrm) < 0f)
                {
                    Vector3 tmp = b; b = c; c = tmp;
                    Vector2 ut = ub; ub = uc; uc = ut;
                    n = -n;
                }
                Vector3 nn = desiredNrm.sqrMagnitude > 1e-6f ? desiredNrm.normalized : n.normalized;
                int i = Verts.Count;
                Verts.Add(a); Verts.Add(b); Verts.Add(c);
                Norms.Add(nn); Norms.Add(nn); Norms.Add(nn);
                Uvs.Add(ua); Uvs.Add(ub); Uvs.Add(uc);
                Cols.Add(col); Cols.Add(col); Cols.Add(col);
                Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
            }

            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 desiredNrm,
                Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color col)
            {
                AddTri(a, b, c, desiredNrm, ua, ub, uc, col);
                AddTri(a, c, d, desiredNrm, ua, uc, ud, col);
            }

            public void AddOrientedBox(Vector3 center, Vector3 size, Quaternion rot, Color col,
                float uvX = 0.1f, float aoBot = 0.08f, float aoTop = 0.92f)
            {
                float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
                Vector3 p000 = center + rot * new Vector3(-hx, -hy, -hz);
                Vector3 p100 = center + rot * new Vector3( hx, -hy, -hz);
                Vector3 p110 = center + rot * new Vector3( hx,  hy, -hz);
                Vector3 p010 = center + rot * new Vector3(-hx,  hy, -hz);
                Vector3 p001 = center + rot * new Vector3(-hx, -hy,  hz);
                Vector3 p101 = center + rot * new Vector3( hx, -hy,  hz);
                Vector3 p111 = center + rot * new Vector3( hx,  hy,  hz);
                Vector3 p011 = center + rot * new Vector3(-hx,  hy,  hz);

                Vector2 ub = new Vector2(uvX, aoBot);
                Vector2 ut = new Vector2(uvX, aoTop);
                AddQuad(p001, p101, p111, p011, rot * Vector3.forward, ub, ub, ut, ut, col);
                AddQuad(p100, p000, p010, p110, rot * Vector3.back, ub, ub, ut, ut, col);
                AddQuad(p101, p100, p110, p111, rot * Vector3.right, ub, ub, ut, ut, col);
                AddQuad(p000, p001, p011, p010, rot * Vector3.left, ub, ub, ut, ut, col);
                AddQuad(p011, p111, p110, p010, rot * Vector3.up, ut, ut, ut, ut, col);
                AddQuad(p000, p100, p101, p001, rot * Vector3.down, ub, ub, ub, ub, col);
            }

            public void AddCylinder(Vector3 baseCenter, float rBot, float rTop, float height, int segs,
                Color col, float uvX = 0.1f, float aoBot = 0.08f, float aoTop = 0.92f, bool capTop = true)
            {
                Vector2 ub = new Vector2(uvX, aoBot);
                Vector2 ut = new Vector2(uvX, aoTop);
                Vector3 topCenter = baseCenter + new Vector3(0f, height, 0f);
                for (int i = 0; i < segs; i++)
                {
                    float a0 = (i / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                    float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                    float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                    Vector3 b0 = baseCenter + new Vector3(c0 * rBot, 0f, s0 * rBot);
                    Vector3 b1 = baseCenter + new Vector3(c1 * rBot, 0f, s1 * rBot);
                    Vector3 t1 = topCenter + new Vector3(c1 * rTop, 0f, s1 * rTop);
                    Vector3 t0 = topCenter + new Vector3(c0 * rTop, 0f, s0 * rTop);
                    float am = (a0 + a1) * 0.5f;
                    Vector3 n = new Vector3(Mathf.Cos(am), (rBot - rTop) / Mathf.Max(0.1f, height), Mathf.Sin(am));
                    AddQuad(b0, b1, t1, t0, n, ub, ub, ut, ut, col);
                    if (capTop && rTop > 0.01f)
                        AddTri(topCenter, t0, t1, Vector3.up, ut, ut, ut, col);
                }
            }

            public void AddGableRoof(Vector3 baseCenter, float w, float d, float peakH, Quaternion rot, Color roofCol, Color gableCol)
            {
                float hw = w * 0.5f + 0.42f;
                float hd = d * 0.5f + 0.42f;
                Vector3 bl = baseCenter + rot * new Vector3(-hw, 0f, -hd);
                Vector3 br = baseCenter + rot * new Vector3( hw, 0f, -hd);
                Vector3 fr = baseCenter + rot * new Vector3( hw, 0f,  hd);
                Vector3 fl = baseCenter + rot * new Vector3(-hw, 0f,  hd);
                Vector3 rl = baseCenter + rot * new Vector3(-hw, peakH, 0f);
                Vector3 rr = baseCenter + rot * new Vector3( hw, peakH, 0f);
                Vector2 u = new Vector2(0.1f, 0.92f);

                AddQuad(fl, fr, rr, rl, rot * new Vector3(0f, hd, peakH), u, u, u, u, roofCol);
                AddQuad(br, bl, rl, rr, rot * new Vector3(0f, -hd, peakH), u, u, u, u, roofCol);
                AddTri(bl, fl, rl, rot * Vector3.left, u, u, u, gableCol);
                AddTri(fr, br, rr, rot * Vector3.right, u, u, u, gableCol);
            }

            public void AddHippedRoof(Vector3 baseCenter, float w, float d, float peakH, Quaternion rot, Color roofCol)
            {
                float hw = w * 0.5f + 0.42f;
                float hd = d * 0.5f + 0.42f;
                float ridge = Mathf.Max(0.4f, hw - hd * 0.65f);
                Vector3 bl = baseCenter + rot * new Vector3(-hw, 0f, -hd);
                Vector3 br = baseCenter + rot * new Vector3( hw, 0f, -hd);
                Vector3 fr = baseCenter + rot * new Vector3( hw, 0f,  hd);
                Vector3 fl = baseCenter + rot * new Vector3(-hw, 0f,  hd);
                Vector3 rl = baseCenter + rot * new Vector3(-ridge, peakH, 0f);
                Vector3 rr = baseCenter + rot * new Vector3( ridge, peakH, 0f);
                Vector2 u = new Vector2(0.1f, 0.92f);

                AddQuad(fl, fr, rr, rl, rot * new Vector3(0f, 1f, 1f), u, u, u, u, roofCol);
                AddQuad(br, bl, rl, rr, rot * new Vector3(0f, 1f, -1f), u, u, u, u, roofCol);
                AddTri(bl, fl, rl, rot * new Vector3(-1f, 1f, 0f), u, u, u, roofCol);
                AddTri(fr, br, rr, rot * new Vector3(1f, 1f, 0f), u, u, u, roofCol);
            }

            public void AddPyramidRoof(Vector3 baseCenter, float halfSize, float peakH, Quaternion rot, Color roofCol)
            {
                Vector3 bl = baseCenter + rot * new Vector3(-halfSize, 0f, -halfSize);
                Vector3 br = baseCenter + rot * new Vector3( halfSize, 0f, -halfSize);
                Vector3 fr = baseCenter + rot * new Vector3( halfSize, 0f,  halfSize);
                Vector3 fl = baseCenter + rot * new Vector3(-halfSize, 0f,  halfSize);
                Vector3 apex = baseCenter + rot * new Vector3(0f, peakH, 0f);
                Vector2 u = new Vector2(0.1f, 0.94f);
                AddTri(fl, fr, apex, rot * new Vector3(0f, 0.7f, 1f), u, u, u, roofCol);
                AddTri(br, bl, apex, rot * new Vector3(0f, 0.7f, -1f), u, u, u, roofCol);
                AddTri(bl, fl, apex, rot * new Vector3(-1f, 0.7f, 0f), u, u, u, roofCol);
                AddTri(fr, br, apex, rot * new Vector3(1f, 0.7f, 0f), u, u, u, roofCol);
            }

            public void AddCanopyPuff(Vector3 center, float rx, float ry, float rz, Color col, float swayBot, float swayTop)
            {
                // Low-poly 2-ring faceted puffball (16 tris) with warm sunlit top & lush shadow belly
                const int segs = 6;
                Vector3 top = center + new Vector3(0f, ry, 0f);
                Vector3 bot = center + new Vector3(0f, -ry * 0.65f, 0f);
                Color topCol = new Color(Mathf.Clamp01(col.r * 1.12f), Mathf.Clamp01(col.g * 1.10f), Mathf.Clamp01(col.b * 1.02f));
                Color botCol = new Color(col.r * 0.78f, col.g * 0.82f, col.b * 0.88f);
                Vector2 ut = new Vector2(0f, swayTop);
                Vector2 um = new Vector2(0f, Mathf.Lerp(swayBot, swayTop, 0.55f));
                Vector2 ub = new Vector2(0f, swayBot);
                for (int i = 0; i < segs; i++)
                {
                    float a0 = (i / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                    Vector3 r0 = center + new Vector3(Mathf.Cos(a0) * rx, 0f, Mathf.Sin(a0) * rz);
                    Vector3 r1 = center + new Vector3(Mathf.Cos(a1) * rx, 0f, Mathf.Sin(a1) * rz);
                    Vector3 n = new Vector3(Mathf.Cos((a0 + a1) * 0.5f), 0.55f, Mathf.Sin((a0 + a1) * 0.5f));
                    AddTri(r0, r1, top, n, um, um, ut, topCol);
                    AddTri(r1, r0, bot, new Vector3(n.x, -0.6f, n.z), um, um, ub, botCol);
                }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (Verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.vertices = Verts.ToArray();
                m.normals = Norms.ToArray();
                m.uv = Uvs.ToArray();
                m.colors = Cols.ToArray();
                m.triangles = Tris.ToArray();
                m.RecalculateBounds();
                return m;
            }
        }

        [SerializeField] private List<Transform> _seagulls = new List<Transform>();
        [SerializeField] private List<Transform> _motes = new List<Transform>();
        [SerializeField] private List<Vector3> _moteBases = new List<Vector3>();
        [SerializeField] private BoatController heroBoat;
        [SerializeField] private Transform lighthouseBeacon;
        [SerializeField] private Material skyMaterial;
        [SerializeField] private Material waterMaterial;
        [SerializeField] private Material terrainMaterial;
        [SerializeField] private Material archMaterial;
        [SerializeField] private Material vegetationMaterial;

        [Header("Real Poly Haven PBR Textures")]
        [SerializeField] private Texture2D sandTex;
        [SerializeField] private Texture2D grassTex;
        [SerializeField] private Texture2D cliffTex;
        [SerializeField] private Texture2D stoneTex;
        [SerializeField] private Texture2D plasterTex;

        [Header("Real Sculpted GLB Prefabs")]
        [SerializeField] private GameObject datePalmPrefab;
        [SerializeField] private GameObject elmTreePrefab;
        [SerializeField] private GameObject oakTreePrefab;
        [SerializeField] private GameObject lampClassicPrefab;
        [SerializeField] private GameObject benchParkPrefab;
        [SerializeField] private GameObject fountainPrefab;
        [SerializeField] private GameObject planterRoundPrefab;

        public void SetVisualAssets(
            Texture2D sand, Texture2D grass, Texture2D cliff, Texture2D stone, Texture2D plaster,
            GameObject datePalm, GameObject elmTree, GameObject oakTree,
            GameObject lampClassic, GameObject benchPark, GameObject fountain, GameObject planterRound)
        {
            sandTex = sand;
            grassTex = grass;
            cliffTex = cliff;
            stoneTex = stone;
            plasterTex = plaster;
            datePalmPrefab = datePalm;
            elmTreePrefab = elmTree;
            oakTreePrefab = oakTree;
            lampClassicPrefab = lampClassic;
            benchParkPrefab = benchPark;
            fountainPrefab = fountain;
            planterRoundPrefab = planterRound;
        }

        public Vector3 PlayerSpawnWorld => new Vector3(CoastalWorldMath.PlayerSpawnX, CoastalWorldMath.QuayY + 0.14f, CoastalWorldMath.PlayerSpawnZ);
        public float PlayerSpawnYawDeg => CoastalWorldMath.PlayerSpawnYawDeg;
        public BoatController HeroBoat => heroBoat;
        public Transform LighthouseBeacon => lighthouseBeacon;
        public Material SkyMaterial => skyMaterial;
        public Material WaterMaterial => waterMaterial;
        public Material TerrainMaterial => terrainMaterial;
        public Material ArchMaterial => archMaterial;
        public Material VegetationMaterial => vegetationMaterial;

        public bool HasValidBakedWorld()
        {
            Transform ter = transform.Find("Coastal_Terrain");
            Transform oce = transform.Find("Coastal_Ocean");
            Transform arc = transform.Find("Coastal_Architecture");
            if (ter == null || oce == null || arc == null) return false;
            var tm = ter.GetComponent<MeshFilter>();
            var om = oce.GetComponent<MeshFilter>();
            var am = arc.GetComponent<MeshFilter>();
            return tm != null && tm.sharedMesh != null && om != null && om.sharedMesh != null && am != null && am.sharedMesh != null;
        }

        public void EnsureRuntimeReferences()
        {
            if (heroBoat == null)
            {
                Transform hb = transform.Find("Sailboat_Hero");
                if (hb != null) heroBoat = hb.GetComponent<BoatController>();
                if (heroBoat == null) heroBoat = GetComponentInChildren<BoatController>();
            }
            if (lighthouseBeacon == null)
                lighthouseBeacon = transform.Find("Lighthouse_Beacon");
            if (waterMaterial == null) waterMaterial = GetChildMat("Coastal_Ocean");
            if (terrainMaterial == null) terrainMaterial = GetChildMat("Coastal_Terrain");
            if (archMaterial == null) archMaterial = GetChildMat("Coastal_Architecture");
            if (vegetationMaterial == null) vegetationMaterial = GetChildMat("Coastal_Vegetation");
            if (skyMaterial == null && RenderSettings.skybox != null)
                skyMaterial = RenderSettings.skybox;

            if (_seagulls == null) _seagulls = new List<Transform>();
            if (_seagulls.Count == 0)
            {
                for (int i = 0; i < 2; i++)
                {
                    Transform g = transform.Find($"Seagull_{i}");
                    if (g != null) _seagulls.Add(g);
                }
            }
            if (_motes == null) _motes = new List<Transform>();
            if (_moteBases == null) _moteBases = new List<Vector3>();
            if (_motes.Count == 0)
            {
                for (int i = 0; i < 8; i++)
                {
                    Transform m = transform.Find($"AmbientMote_{i}");
                    if (m != null)
                    {
                        _motes.Add(m);
                        _moteBases.Add(m.position);
                    }
                }
            }
        }

        private Material GetChildMat(string childName)
        {
            Transform c = transform.Find(childName);
            if (c == null) return null;
            var mr = c.GetComponent<MeshRenderer>();
            return mr != null ? mr.sharedMaterial : null;
        }

        public void GenerateWorld()
        {
            ClearChildren();
            CreateMaterials();

            BuildTerrain();
            BuildOcean();

            var arch = new MeshBuilder();
            var veg = new MeshBuilder();
            var collidersRoot = new GameObject("World_Colliders");
            collidersRoot.transform.SetParent(transform, false);

            BuildHarborAndBridge(arch, collidersRoot.transform);
            BuildTownBuildings(arch, collidersRoot.transform);
            BuildLandmarks(arch, collidersRoot.transform);
            BuildHarborProps(arch);
            BuildVegetation(veg);

            CreateBatchedObject("Coastal_Architecture", arch.ToMesh("Mesh_CoastalArchitecture"), archMaterial, castShadows: true);
            CreateBatchedObject("Coastal_Vegetation", veg.ToMesh("Mesh_CoastalVegetation"), vegetationMaterial, castShadows: true);

            BuildBoats();
            BuildLivingDetails();
        }

        private void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject c = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            _seagulls.Clear();
            _motes.Clear();
            _moteBases.Clear();
        }

        private void CreateMaterials()
        {
            skyMaterial = MakeSkyMat("Custom/CoastalSky", "Mat_CoastalSky");
            waterMaterial = MakeMat("Custom/CoastalWater", "Mat_CoastalWater");
            terrainMaterial = MakeMat("Custom/CoastalTerrain", "Mat_CoastalTerrain");
            archMaterial = MakeMat("Custom/StylizedArchitecture", "Mat_StylizedArchitecture");
            vegetationMaterial = MakeMat("Custom/CoastalVegetation", "Mat_CoastalVegetation");

            if (terrainMaterial != null)
            {
                if (sandTex != null && terrainMaterial.HasProperty("_SandTex")) terrainMaterial.SetTexture("_SandTex", sandTex);
                if (grassTex != null && terrainMaterial.HasProperty("_GrassTex")) terrainMaterial.SetTexture("_GrassTex", grassTex);
                if (cliffTex != null && terrainMaterial.HasProperty("_CliffTex")) terrainMaterial.SetTexture("_CliffTex", cliffTex);
                if (stoneTex != null && terrainMaterial.HasProperty("_StoneTex")) terrainMaterial.SetTexture("_StoneTex", stoneTex);
            }
            if (archMaterial != null && plasterTex != null && archMaterial.HasProperty("_PlasterTex"))
            {
                archMaterial.SetTexture("_PlasterTex", plasterTex);
            }
        }

        private static Material MakeSkyMat(string shaderName, string matName)
        {
            Shader s = Shader.Find(shaderName);
            if (s == null || s.name == "Hidden/InternalErrorShader")
                s = Shader.Find("Skybox/Procedural");
            if (s == null) return null;
            return new Material(s) { name = matName };
        }

        private static Material MakeMat(string shaderName, string matName)
        {
            Shader s = Shader.Find(shaderName);
            if (s == null || s.name == "Hidden/InternalErrorShader")
                s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null)
                s = Shader.Find("Standard");
            var m = new Material(s) { name = matName, enableInstancing = true };
            return m;
        }

        private void CreateBatchedObject(string name, Mesh mesh, Material mat, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        private static float NonUniformCoord(int idx, int segs, float halfExtent)
        {
            // Denser (~2.8–4m) near cove/town [-220..220], stretching smoothly out to ±800m horizon!
            float u = (idx / (float)segs) * 2f - 1f; // [-1..1]
            float sign = u < 0f ? -1f : 1f;
            float a = Mathf.Abs(u);
            float curved = a * 0.34f + a * a * 0.66f;
            return sign * curved * halfExtent;
        }

        private void BuildTerrain()
        {
            const int segs = 124;
            int side = segs + 1;
            var verts = new Vector3[side * side];
            var norms = new Vector3[side * side];
            var cols = new Color[side * side];
            var tris = new int[segs * segs * 6];

            for (int z = 0; z < side; z++)
            {
                float wz = NonUniformCoord(z, segs, CoastalWorldMath.WorldHalfExtent);
                for (int x = 0; x < side; x++)
                {
                    float wx = NonUniformCoord(x, segs, CoastalWorldMath.WorldHalfExtent);
                    float y = CoastalWorldMath.SampleHeight(wx, wz);
                    int idx = z * side + x;
                    verts[idx] = new Vector3(wx, y, wz);

                    // Central-difference analytic terrain normal
                    const float eps = 1.6f;
                    float hl = CoastalWorldMath.SampleHeight(wx - eps, wz);
                    float hr = CoastalWorldMath.SampleHeight(wx + eps, wz);
                    float hd = CoastalWorldMath.SampleHeight(wx, wz - eps);
                    float hu = CoastalWorldMath.SampleHeight(wx, wz + eps);
                    norms[idx] = new Vector3(hl - hr, 2f * eps, hd - hu).normalized;

                    CoastalPathSample pm = CoastalWorldMath.SamplePathMask(wx, wz);
                    cols[idx] = new Color(pm.Cobble, pm.Plaza, pm.MeadowBoost, 1f);
                }
            }

            int ti = 0;
            for (int z = 0; z < segs; z++)
            {
                for (int x = 0; x < segs; x++)
                {
                    int i0 = z * side + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + side;
                    int i3 = i2 + 1;
                    // +Y upward winding in Unity LH: (i0, i2, i1), (i1, i2, i3)
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }

            var mesh = new Mesh { name = "Mesh_CoastalTerrain" };
            if (verts.Length > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();

            var go = new GameObject("Coastal_Terrain");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = terrainMaterial;
            mr.receiveShadows = true;
            mr.shadowCastingMode = ShadowCastingMode.On;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            int gLayer = LayerMask.NameToLayer("Ground");
            if (gLayer >= 0) go.layer = gLayer;
        }

        private void BuildOcean()
        {
            const int segs = 108;
            int side = segs + 1;
            var verts = new Vector3[side * side];
            var cols = new Color[side * side];
            var tris = new int[segs * segs * 6];

            for (int z = 0; z < side; z++)
            {
                float wz = NonUniformCoord(z, segs, CoastalWorldMath.WorldHalfExtent);
                for (int x = 0; x < side; x++)
                {
                    float wx = NonUniformCoord(x, segs, CoastalWorldMath.WorldHalfExtent);
                    int idx = z * side + x;
                    verts[idx] = new Vector3(wx, CoastalWorldMath.SeaLevel, wz);
                    float depth = CoastalWorldMath.SampleShoreDepth01(wx, wz);
                    cols[idx] = new Color(depth, 0f, 0f, 1f);
                }
            }

            int ti = 0;
            for (int z = 0; z < segs; z++)
            {
                for (int x = 0; x < segs; x++)
                {
                    int i0 = z * side + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + side;
                    int i3 = i2 + 1;
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }

            var mesh = new Mesh { name = "Mesh_CoastalOcean" };
            if (verts.Length > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            CreateBatchedObject("Coastal_Ocean", mesh, waterMaterial, castShadows: false);
        }

        private static void AddBoxCollider(Transform parent, string name, Vector3 pos, Vector3 size, float yawDeg = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            int gLayer = LayerMask.NameToLayer("Building");
            if (gLayer >= 0) go.layer = gLayer;
        }

        private void BuildHarborAndBridge(MeshBuilder b, Transform cols)
        {
            Color stone = new Color(0.76f, 0.72f, 0.65f);
            Color stoneDark = new Color(0.58f, 0.54f, 0.49f);
            Color coping = new Color(0.86f, 0.82f, 0.74f);
            Color wood = new Color(0.46f, 0.31f, 0.19f);
            Color woodLight = new Color(0.58f, 0.41f, 0.25f);
            Color iron = new Color(0.18f, 0.20f, 0.24f);

            // Stone Harbor Seawall & crisp coping lip along z = -12
            b.AddOrientedBox(new Vector3(2f, 0.2f, -12.3f), new Vector3(134f, 4.6f, 1.4f), Quaternion.identity, stone, 0.1f, 0.0f, 0.90f);
            b.AddOrientedBox(new Vector3(2f, CoastalWorldMath.QuayY + 0.12f, -12.1f), new Vector3(134.4f, 0.28f, 1.6f), Quaternion.identity, coping, 0.1f, 0.75f, 0.96f);

            // Seawall retaining faces under Old Town & Piazza terraces
            b.AddOrientedBox(new Vector3(0f, 4.3f, 25.5f), new Vector3(124f, 4.2f, 1.2f), Quaternion.identity, stoneDark, 0.1f, 0.0f, 0.88f);
            b.AddOrientedBox(new Vector3(0f, 9.1f, 70.5f), new Vector3(96f, 6.2f, 1.4f), Quaternion.identity, stoneDark, 0.1f, 0.0f, 0.88f);

            // Retaining parapet walls with clear openings at ramps (-8.5..8.5 and -46..-38)
            b.AddOrientedBox(new Vector3(-25f, CoastalWorldMath.OldTownY + 0.45f, 28.2f), new Vector3(24f, 0.9f, 0.55f), Quaternion.identity, coping);
            b.AddOrientedBox(new Vector3(34f, CoastalWorldMath.OldTownY + 0.45f, 28.2f), new Vector3(50f, 0.9f, 0.55f), Quaternion.identity, coping);
            b.AddOrientedBox(new Vector3(-28f, CoastalWorldMath.PiazzaY + 0.48f, 74.0f), new Vector3(36f, 0.96f, 0.55f), Quaternion.identity, coping);
            b.AddOrientedBox(new Vector3(28f, CoastalWorldMath.PiazzaY + 0.48f, 74.0f), new Vector3(36f, 0.96f, 0.55f), Quaternion.identity, coping);

            // Mooring iron bollards along seawall
            for (float x = -56f; x <= 60f; x += 14f)
            {
                b.AddCylinder(new Vector3(x, CoastalWorldMath.QuayY + 0.2f, -12.1f), 0.22f, 0.20f, 0.58f, 8, iron);
                b.AddCylinder(new Vector3(x, CoastalWorldMath.QuayY + 0.78f, -12.1f), 0.28f, 0.26f, 0.12f, 8, iron);
            }

            // 2 Timber Harbor Piers extending south into shimmering turquoise bay
            BuildTimberPier(b, cols, CoastalWorldMath.MainPierX, CoastalWorldMath.MainPierStartZ, CoastalWorldMath.MainPierEndZ, 4.8f, CoastalWorldMath.MainPierDeckY, wood, woodLight, true);
            BuildTimberPier(b, cols, CoastalWorldMath.MarketPierX, CoastalWorldMath.MarketPierStartZ, CoastalWorldMath.MarketPierEndZ, 4.4f, CoastalWorldMath.MarketPierDeckY, wood, woodLight, false);

            // Stone Arch Footbridge across western tidal inlet (x = -80..-60, z = -8)
            float brZ = -8.0f;
            const float brW = 4.2f;
            const int segs = 12;
            for (int i = 0; i < segs; i++)
            {
                float t0 = i / (float)segs;
                float t1 = (i + 1) / (float)segs;
                float tm = (t0 + t1) * 0.5f;
                float x = Mathf.Lerp(-79f, -61f, tm);
                float segLen = 18.2f / segs;
                float archY = CoastalWorldMath.QuayY + 0.12f + Mathf.Sin(tm * Mathf.PI) * 1.15f;
                float slope = Mathf.Cos(tm * Mathf.PI) * 1.15f * Mathf.PI / 18f;
                Quaternion rot = Quaternion.Euler(0f, 0f, Mathf.Atan(slope) * Mathf.Rad2Deg);
                b.AddOrientedBox(new Vector3(x, archY - 0.35f, brZ), new Vector3(segLen + 0.18f, 0.70f, brW), rot, stone);
                // Side parapets
                b.AddOrientedBox(new Vector3(x, archY + 0.42f, brZ + brW * 0.5f - 0.18f), new Vector3(segLen + 0.12f, 0.85f, 0.36f), rot, coping);
                b.AddOrientedBox(new Vector3(x, archY + 0.42f, brZ - brW * 0.5f + 0.18f), new Vector3(segLen + 0.12f, 0.85f, 0.36f), rot, coping);
            }
            AddBoxCollider(cols, "Col_StoneBridgeDeck", new Vector3(-70f, CoastalWorldMath.QuayY + 0.25f, brZ), new Vector3(19f, 0.5f, brW));
            // Solid parapet guardrails along both sides of Stone Arch Bridge
            AddBoxCollider(cols, "Col_BridgeRailN", new Vector3(-70f, CoastalWorldMath.QuayY + 1.15f, brZ + brW * 0.5f), new Vector3(19.5f, 1.8f, 0.4f));
            AddBoxCollider(cols, "Col_BridgeRailS", new Vector3(-70f, CoastalWorldMath.QuayY + 1.15f, brZ - brW * 0.5f), new Vector3(19.5f, 1.8f, 0.4f));
            // Smooth stone approach ramps connecting bridge cleanly onto west beach sand & east quay!
            b.AddOrientedBox(new Vector3(-83.0f, 1.85f, brZ), new Vector3(6.4f, 0.85f, brW + 0.2f), Quaternion.Euler(0f, 0f, 13.5f), stone);
            var wrGo = new GameObject("Col_BridgeWestRamp");
            wrGo.transform.SetParent(cols, false);
            wrGo.transform.position = new Vector3(-83.0f, 1.85f, brZ);
            wrGo.transform.rotation = Quaternion.Euler(0f, 0f, 13.5f);
            wrGo.AddComponent<BoxCollider>().size = new Vector3(6.4f, 0.85f, brW + 0.2f);
            b.AddOrientedBox(new Vector3(-79.5f, 1.0f, brZ), new Vector3(2.8f, 3.8f, brW + 0.8f), Quaternion.identity, stoneDark);
            b.AddOrientedBox(new Vector3(-60.5f, 1.0f, brZ), new Vector3(2.8f, 3.8f, brW + 0.8f), Quaternion.identity, stoneDark);

            // Seawall invisible safety barrier along z = -12.3 leaving wide clear openings at Main Pier (-24) and Market Pier (+28)
            AddBoxCollider(cols, "Col_SeawallRailW", new Vector3(-45.5f, CoastalWorldMath.QuayY + 1.0f, -12.3f), new Vector3(36.0f, 2.0f, 0.55f));
            AddBoxCollider(cols, "Col_SeawallRailM", new Vector3(2.0f, CoastalWorldMath.QuayY + 1.0f, -12.3f), new Vector3(46.5f, 2.0f, 0.55f));
            AddBoxCollider(cols, "Col_SeawallRailE", new Vector3(49.5f, CoastalWorldMath.QuayY + 1.0f, -12.3f), new Vector3(37.5f, 2.0f, 0.55f));
        }

        private void BuildTimberPier(MeshBuilder b, Transform cols, float cx, float zStart, float zEnd, float width, float deckY,
            Color wood, Color woodLight, bool addBunting)
        {
            float len = Mathf.Abs(zStart - zEnd);
            float zMid = (zStart + zEnd) * 0.5f;
            // Walkable ramp connecting QuayY (2.40) -> Pier DeckY (1.95)
            float rampLen = 3.2f;
            float rampAngle = Mathf.Atan2(CoastalWorldMath.QuayY - deckY, rampLen) * Mathf.Rad2Deg;
            b.AddOrientedBox(new Vector3(cx, (CoastalWorldMath.QuayY + deckY) * 0.5f - 0.12f, zStart - rampLen * 0.5f),
                new Vector3(width, 0.28f, rampLen + 0.4f), Quaternion.Euler(rampAngle, 0f, 0f), woodLight);
            AddBoxCollider(cols, $"Col_PierRamp_{cx:F0}", new Vector3(cx, (CoastalWorldMath.QuayY + deckY) * 0.5f - 0.1f, zStart - rampLen * 0.5f),
                new Vector3(width, 0.3f, rampLen + 0.6f), 0f);

            // Planked timber deck (individual slight tone variation)
            float deckLen = len - rampLen + 0.6f;
            float deckStart = zStart - rampLen;
            int planks = Mathf.RoundToInt(deckLen / 0.85f);
            for (int i = 0; i < planks; i++)
            {
                float pz = deckStart - (i + 0.5f) * (deckLen / planks);
                Color pc = (i % 2 == 0) ? woodLight : Color.Lerp(woodLight, wood, 0.45f);
                b.AddOrientedBox(new Vector3(cx, deckY - 0.12f, pz), new Vector3(width, 0.24f, (deckLen / planks) - 0.06f), Quaternion.identity, pc);
            }
            AddBoxCollider(cols, $"Col_PierDeck_{cx:F0}", new Vector3(cx, deckY - 0.15f, (deckStart + zEnd) * 0.5f), new Vector3(width, 0.32f, deckLen));

            // Weathered pilings down to seabed + mooring posts rising above deck
            for (float z = zStart - 2.5f; z >= zEnd + 0.5f; z -= 4.2f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float px = cx + s * (width * 0.46f);
                    b.AddCylinder(new Vector3(px, -4.5f, z), 0.24f, 0.21f, deckY + 5.55f, 7, wood);
                }
            }

            // Harbor lantern posts at pier tip
            AddLanternPost(b, new Vector3(cx - width * 0.42f, deckY, zEnd + 1.0f), 3.4f);
            AddLanternPost(b, new Vector3(cx + width * 0.42f, deckY, zEnd + 1.0f), 3.4f);

            // Festive harbor pennant bunting between pier lamp posts!
            if (addBunting)
            {
                Color[] flags =
                {
                    new Color(0.88f, 0.24f, 0.22f),
                    new Color(0.96f, 0.74f, 0.18f),
                    new Color(0.18f, 0.62f, 0.78f),
                    new Color(0.95f, 0.94f, 0.90f)
                };
                int count = 7;
                for (int i = 0; i < count; i++)
                {
                    float u0 = i / (float)count;
                    float u1 = (i + 1) / (float)count;
                    float x0 = Mathf.Lerp(cx - width * 0.42f, cx + width * 0.42f, u0);
                    float x1 = Mathf.Lerp(cx - width * 0.42f, cx + width * 0.42f, u1);
                    float sag0 = Mathf.Sin(u0 * Mathf.PI) * 0.55f;
                    float sag1 = Mathf.Sin(u1 * Mathf.PI) * 0.55f;
                    Vector3 p0 = new Vector3(x0, deckY + 3.25f - sag0, zEnd + 1.0f);
                    Vector3 p1 = new Vector3(x1, deckY + 3.25f - sag1, zEnd + 1.0f);
                    Vector3 tip = (p0 + p1) * 0.5f + new Vector3(0f, -0.58f, 0.06f);
                    Color fc = flags[i % flags.Length];
                    b.AddTri(p0, p1, tip, Vector3.back, new Vector2(0.1f, 0.9f), new Vector2(0.1f, 0.9f), new Vector2(0.1f, 0.9f), fc);
                    b.AddTri(p1, p0, tip, Vector3.forward, new Vector2(0.1f, 0.9f), new Vector2(0.1f, 0.9f), new Vector2(0.1f, 0.9f), fc);
                }
            }
        }

        private void BuildTownBuildings(MeshBuilder b, Transform cols)
        {
            CoastalHouseSpec[] houses = CoastalWorldMath.BuildTownLayout();
            Color stonePlinth = new Color(0.72f, 0.68f, 0.61f);
            Color trimCream = new Color(0.96f, 0.94f, 0.89f);
            Color glassTint = new Color(0.24f, 0.48f, 0.68f);
            Color doorWood = new Color(0.32f, 0.20f, 0.12f);
            Color iron = new Color(0.16f, 0.18f, 0.22f);

            for (int i = 0; i < houses.Length; i++)
            {
                CoastalHouseSpec h = houses[i];
                Quaternion rot = Quaternion.Euler(0f, h.YawDeg, 0f);
                Vector3 basePos = new Vector3(h.X, h.BaseY, h.Z);
                float wallH = h.TotalWallHeight;
                Color wall = new Color(h.WallColor.R, h.WallColor.G, h.WallColor.B);
                Color roof = new Color(h.RoofColor.R, h.RoofColor.G, h.RoofColor.B);
                Color shutter = new Color(h.ShutterColor.R, h.ShutterColor.G, h.ShutterColor.B);
                Color awning = new Color(h.AwningColor.R, h.AwningColor.G, h.AwningColor.B);

                // Deep foundation skirt extending 3.2m downward so ZERO houses ever float on slopes
                b.AddOrientedBox(basePos + new Vector3(0f, -1.6f, 0f), new Vector3(h.Width + 0.3f, 3.2f, h.Depth + 0.3f), rot, stonePlinth, 0.1f, 0.0f, 0.30f);

                // Main stucco body
                b.AddOrientedBox(basePos + new Vector3(0f, wallH * 0.5f, 0f), new Vector3(h.Width, wallH, h.Depth), rot, wall, 0.1f, 0.06f, 0.96f);

                // Ground stone plinth band & upper cornice molding
                b.AddOrientedBox(basePos + new Vector3(0f, 0.42f, 0f), new Vector3(h.Width + 0.22f, 0.84f, h.Depth + 0.22f), rot, stonePlinth, 0.1f, 0.02f, 0.35f);
                b.AddOrientedBox(basePos + new Vector3(0f, wallH - 0.16f, 0f), new Vector3(h.Width + 0.42f, 0.34f, h.Depth + 0.42f), rot, trimCream, 0.1f, 0.82f, 0.98f);

                // Roof geometry (Gabled / Hipped / Pyramidal)
                Vector3 roofBase = basePos + new Vector3(0f, wallH, 0f);
                float peakH = 2.0f + (i % 3) * 0.45f;
                if (h.Roof == CoastalRoofStyle.Hipped)
                    b.AddHippedRoof(roofBase, h.Width, h.Depth, peakH, rot, roof);
                else if (h.Roof == CoastalRoofStyle.Pyramidal)
                    b.AddPyramidRoof(roofBase, Mathf.Max(h.Width, h.Depth) * 0.54f, peakH + 0.4f, rot, roof);
                else
                    b.AddGableRoof(roofBase, h.Width, h.Depth, peakH, rot, roof, wall);

                if (h.HasChimney)
                {
                    Vector3 chimPos = roofBase + rot * new Vector3(h.Width * 0.24f, peakH * 0.55f + 0.65f, -h.Depth * 0.16f);
                    b.AddOrientedBox(chimPos, new Vector3(0.68f, 1.5f, 0.68f), rot, stonePlinth);
                    b.AddOrientedBox(chimPos + new Vector3(0f, 0.82f, 0f), new Vector3(0.84f, 0.18f, 0.84f), rot, roof);
                }

                // Front face (+Z in house local space) — arched commercial arcade, door & awnings
                float frontZ = h.Depth * 0.5f;
                int colsCount = Mathf.Max(2, Mathf.FloorToInt(h.Width / 2.9f));
                if (h.HasArcade)
                {
                    // Shopfront arcade pilasters + colorful striped fabric awning!
                    for (int a = 0; a <= colsCount; a++)
                    {
                        float ax = Mathf.Lerp(-h.Width * 0.44f, h.Width * 0.44f, a / (float)colsCount);
                        Vector3 pPos = basePos + rot * new Vector3(ax, 1.55f, frontZ + 0.48f);
                        b.AddOrientedBox(pPos, new Vector3(0.38f, 3.1f, 0.38f), rot, trimCream);
                    }
                    // Sloped awning strip (alternating vibrant Mediterranean color + cream)
                    int stripes = Mathf.Max(4, Mathf.FloorToInt(h.Width / 1.15f));
                    for (int s = 0; s < stripes; s++)
                    {
                        float sx = Mathf.Lerp(-h.Width * 0.46f, h.Width * 0.46f, (s + 0.5f) / stripes);
                        Color sc = (s % 2 == 0) ? awning : trimCream;
                        Vector3 awPos = basePos + rot * new Vector3(sx, 2.75f, frontZ + 0.92f);
                        b.AddOrientedBox(awPos, new Vector3(h.Width * 0.94f / stripes, 0.12f, 1.65f), rot * Quaternion.Euler(22f, 0f, 0f), sc);
                    }
                }
                // Main wooden doorway
                b.AddOrientedBox(basePos + rot * new Vector3(0f, 1.18f, frontZ + 0.06f), new Vector3(1.28f, 2.36f, 0.18f), rot, doorWood);
                b.AddOrientedBox(basePos + rot * new Vector3(0f, 2.42f, frontZ + 0.14f), new Vector3(1.56f, 0.24f, 0.24f), rot, trimCream);

                // Recessed windows w/ sills, hinged shutters, and glowing night glass (uv.x = 0.78!)
                for (int fl = 0; fl < h.Floors; fl++)
                {
                    float wy = fl * h.FloorHeight + 1.68f;
                    for (int c = 0; c < colsCount; c++)
                    {
                        if (fl == 0 && c == colsCount / 2) continue; // Keep door clear
                        float wx = Mathf.Lerp(-h.Width * 0.34f, h.Width * 0.34f, colsCount == 1 ? 0.5f : c / (float)(colsCount - 1));
                        AddWindowOnFace(b, basePos, rot, new Vector3(wx, wy, frontZ + 0.05f), 1.02f, 1.38f, glassTint, trimCream, shutter);
                        // Also dress back face so town looks finished from Old Town & Piazza hills!
                        AddWindowOnFace(b, basePos, rot * Quaternion.Euler(0f, 180f, 0f), new Vector3(wx, wy, frontZ + 0.05f), 0.96f, 1.24f, glassTint, trimCream, shutter);
                    }

                    // Upper-floor Juliet wrought-iron balconies + French glass balcony door!
                    if (h.HasBalcony && fl >= 1)
                    {
                        float by = fl * h.FloorHeight + 0.22f;
                        b.AddOrientedBox(basePos + rot * new Vector3(0f, by, frontZ + 0.56f), new Vector3(2.8f, 0.18f, 1.08f), rot, trimCream);
                        b.AddOrientedBox(basePos + rot * new Vector3(0f, by + 0.88f, frontZ + 1.05f), new Vector3(2.8f, 0.08f, 0.08f), rot, iron);
                        for (int r = -2; r <= 2; r++)
                            b.AddOrientedBox(basePos + rot * new Vector3(r * 0.62f, by + 0.44f, frontZ + 1.05f), new Vector3(0.06f, 0.82f, 0.06f), rot, iron);
                        AddWindowOnFace(b, basePos, rot, new Vector3(0f, by + 1.15f, frontZ + 0.06f), 1.38f, 2.05f, glassTint, trimCream, shutter);
                    }
                }

                // Side wall windows
                AddWindowOnFace(b, basePos, rot * Quaternion.Euler(0f, 90f, 0f), new Vector3(0f, h.FloorHeight + 1.65f, h.Width * 0.5f + 0.05f), 0.95f, 1.25f, glassTint, trimCream, shutter);
                AddWindowOnFace(b, basePos, rot * Quaternion.Euler(0f, -90f, 0f), new Vector3(0f, h.FloorHeight + 1.65f, h.Width * 0.5f + 0.05f), 0.95f, 1.25f, glassTint, trimCream, shutter);

                // Grounded wall lantern flanking front entrance!
                b.AddOrientedBox(basePos + rot * new Vector3(1.15f, 2.25f, frontZ + 0.28f), new Vector3(0.24f, 0.34f, 0.24f), rot, new Color(1.0f, 0.84f, 0.44f), uvX: 0.82f, aoBot: 0.95f, aoTop: 1.0f);

                // Single clean BoxCollider per building
                AddBoxCollider(cols, $"Col_{h.Id}", basePos + new Vector3(0f, wallH * 0.5f, 0f), new Vector3(h.Width, wallH, h.Depth), h.YawDeg);
            }
        }

        private static void AddWindowOnFace(MeshBuilder b, Vector3 houseBase, Quaternion faceRot, Vector3 localCenter,
            float w, float h, Color glassCol, Color sillCol, Color shutterCol)
        {
            Vector3 nrm = faceRot * Vector3.forward;
            void AddFaceQuad(Vector3 center, float qw, float qh, Color col, float uvX, float aoB, float aoT)
            {
                float hw = qw * 0.5f, hh = qh * 0.5f;
                Vector3 a = houseBase + faceRot * (center + new Vector3(-hw, -hh, 0f));
                Vector3 c0 = houseBase + faceRot * (center + new Vector3( hw, -hh, 0f));
                Vector3 c1 = houseBase + faceRot * (center + new Vector3( hw,  hh, 0f));
                Vector3 d = houseBase + faceRot * (center + new Vector3(-hw,  hh, 0f));
                Vector2 ub = new Vector2(uvX, aoB);
                Vector2 ut = new Vector2(uvX, aoT);
                b.AddQuad(a, c0, c1, d, nrm, ub, ub, ut, ut, col);
            }

            // Emissive glass pane (uv.x = 0.78 -> sky blue by day, warm honey glow at night!)
            AddFaceQuad(localCenter + new Vector3(0f, 0f, 0.04f), w, h, glassCol, 0.78f, 0.92f, 1.0f);
            // Stone sill & lintel
            AddFaceQuad(localCenter + new Vector3(0f, -h * 0.53f, 0.09f), w + 0.28f, 0.16f, sillCol, 0.1f, 0.25f, 0.45f);
            AddFaceQuad(localCenter + new Vector3(0f, h * 0.53f, 0.08f), w + 0.22f, 0.14f, sillCol, 0.1f, 0.65f, 0.85f);
            // Hinged wooden shutters flanking window
            AddFaceQuad(localCenter + new Vector3(-(w * 0.5f + 0.22f), 0f, 0.07f), 0.38f, h * 0.96f, shutterCol, 0.1f, 0.25f, 0.85f);
            AddFaceQuad(localCenter + new Vector3( (w * 0.5f + 0.22f), 0f, 0.07f), 0.38f, h * 0.96f, shutterCol, 0.1f, 0.25f, 0.85f);
        }

        private void BuildLandmarks(MeshBuilder b, Transform cols)
        {
            Color cream = new Color(0.95f, 0.90f, 0.80f);
            Color brick = new Color(0.82f, 0.48f, 0.36f);
            Color stone = new Color(0.72f, 0.68f, 0.61f);
            Color terracotta = new Color(0.78f, 0.32f, 0.20f);
            Color redStripe = new Color(0.80f, 0.20f, 0.18f);
            Color gold = new Color(0.96f, 0.78f, 0.24f);
            Color glowGlass = new Color(1.0f, 0.88f, 0.54f);
            Color water = new Color(0.18f, 0.78f, 0.82f);

            // 1. Novara Campanile Bell Tower (32m tall centerpiece overlooking entire bay!)
            Vector3 cp = new Vector3(0f, CoastalWorldMath.PiazzaY, 98f);
            b.AddOrientedBox(cp + new Vector3(0f, -1.5f, 0f), new Vector3(7.4f, 3.0f, 7.4f), Quaternion.identity, stone);
            b.AddOrientedBox(cp + new Vector3(0f, 3.5f, 0f), new Vector3(6.6f, 7.0f, 6.6f), Quaternion.identity, stone);
            b.AddOrientedBox(cp + new Vector3(0f, 14.5f, 0f), new Vector3(5.6f, 15.0f, 5.6f), Quaternion.identity, brick);
            // Vertical cream corner pilasters
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    b.AddOrientedBox(cp + new Vector3(sx * 2.65f, 14.5f, sz * 2.65f), new Vector3(0.65f, 15.4f, 0.65f), Quaternion.identity, cream);
            // Belfry cornice & arched glowing bell chamber
            b.AddOrientedBox(cp + new Vector3(0f, 22.3f, 0f), new Vector3(6.6f, 0.9f, 6.6f), Quaternion.identity, cream);
            b.AddOrientedBox(cp + new Vector3(0f, 25.0f, 0f), new Vector3(4.6f, 4.4f, 4.6f), Quaternion.identity, glowGlass, uvX: 0.84f, aoBot: 0.96f, aoTop: 1.0f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    b.AddOrientedBox(cp + new Vector3(sx * 2.4f, 25.0f, sz * 2.4f), new Vector3(0.9f, 4.8f, 0.9f), Quaternion.identity, cream);
            b.AddOrientedBox(cp + new Vector3(0f, 27.6f, 0f), new Vector3(6.2f, 0.65f, 6.2f), Quaternion.identity, cream);
            b.AddPyramidRoof(cp + new Vector3(0f, 27.9f, 0f), 3.3f, 6.8f, Quaternion.identity, terracotta);
            b.AddCylinder(cp + new Vector3(0f, 34.5f, 0f), 0.14f, 0.08f, 1.8f, 6, gold);
            b.AddCanopyPuff(cp + new Vector3(0f, 35.6f, 0f), 0.42f, 0.42f, 0.42f, gold, 0f, 0f);
            AddBoxCollider(cols, "Col_Campanile", cp + new Vector3(0f, 15f, 0f), new Vector3(6.8f, 30f, 6.8f));

            // 2. Capo Novara Lighthouse (24m red-and-cream striped icon on East Headland!)
            Vector3 lp = new Vector3(112f, CoastalWorldMath.LighthouseY, -26f);
            b.AddCylinder(lp + new Vector3(0f, -2.5f, 0f), 5.2f, 4.6f, 5.2f, 12, stone);
            for (int band = 0; band < 5; band++)
            {
                float y0 = 2.7f + band * 3.4f;
                float r0 = Mathf.Lerp(3.7f, 2.55f, band / 5f);
                float r1 = Mathf.Lerp(3.7f, 2.55f, (band + 1) / 5f);
                b.AddCylinder(lp + new Vector3(0f, y0, 0f), r0, r1, 3.4f, 12, (band % 2 == 0) ? cream : redStripe);
            }
            b.AddCylinder(lp + new Vector3(0f, 19.7f, 0f), 3.3f, 3.3f, 0.65f, 12, cream);
            b.AddCylinder(lp + new Vector3(0f, 20.35f, 0f), 1.95f, 1.95f, 2.8f, 10, glowGlass, uvX: 0.86f, aoBot: 0.98f, aoTop: 1.0f);
            b.AddCylinder(lp + new Vector3(0f, 23.15f, 0f), 2.45f, 0.05f, 2.6f, 10, redStripe);
            AddBoxCollider(cols, "Col_Lighthouse", lp + new Vector3(0f, 11f, 0f), new Vector3(6.8f, 22f, 6.8f));

            // Separate rotating beacon beam (visible dusk/night!)
            var beaconGo = new GameObject("Lighthouse_Beacon");
            beaconGo.transform.SetParent(transform, false);
            beaconGo.transform.position = lp + new Vector3(0f, 21.8f, 0f);
            Shader beamShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var beamMat = new Material(beamShader) { name = "Mat_LighthouseBeam", enableInstancing = true };
            if (beamMat.HasProperty("_Color")) beamMat.SetColor("_Color", new Color(1.0f, 0.90f, 0.56f, 0.30f));
            if (beamMat.HasProperty("_BaseColor")) beamMat.SetColor("_BaseColor", new Color(1.0f, 0.90f, 0.56f, 0.30f));
            beamMat.renderQueue = (int)RenderQueue.Transparent;
            for (int side = -1; side <= 1; side += 2)
            {
                var cone = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cone.name = $"BeaconBeam_{side}";
                cone.transform.SetParent(beaconGo.transform, false);
                cone.transform.localPosition = new Vector3(0f, -0.4f, side * 14f);
                cone.transform.localScale = new Vector3(2.4f, 1.4f, 26f);
                var cCol = cone.GetComponent<Collider>();
                if (cCol != null) { if (Application.isPlaying) Destroy(cCol); else DestroyImmediate(cCol); }
                var mr = cone.GetComponent<MeshRenderer>();
                mr.sharedMaterial = beamMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            beaconGo.SetActive(false);
            lighthouseBeacon = beaconGo.transform;

            // 3. Western Sea Watchtower (18m medieval stone lookout on West Cliff!)
            Vector3 wp = new Vector3(-132f, CoastalWorldMath.WatchtowerY, -28f);
            b.AddCylinder(wp + new Vector3(0f, -2.5f, 0f), 4.8f, 3.8f, 18.0f, 8, stone);
            b.AddCylinder(wp + new Vector3(0f, 15.5f, 0f), 4.4f, 4.4f, 1.1f, 8, cream);
            for (int c = 0; c < 8; c++)
            {
                float a = c * Mathf.PI * 0.25f;
                Vector3 mp = wp + new Vector3(Mathf.Cos(a) * 3.8f, 17.1f, Mathf.Sin(a) * 3.8f);
                b.AddOrientedBox(mp, new Vector3(1.1f, 1.3f, 0.9f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), stone);
            }
            b.AddOrientedBox(wp + new Vector3(0f, 17.4f, 0f), new Vector3(0.95f, 1.2f, 0.95f), Quaternion.identity, glowGlass, uvX: 0.85f, aoBot: 0.95f, aoTop: 1.0f);
            AddBoxCollider(cols, "Col_Watchtower", wp + new Vector3(0f, 8.5f, 0f), new Vector3(7.5f, 17f, 7.5f));

            // 4. Central Piazza Fountain (0, 12.0, 82) — prefers real sculpted fountain.glb!
            Vector3 fp = new Vector3(0f, CoastalWorldMath.PiazzaY, 82f);
            if (fountainPrefab == null)
            {
                b.AddCylinder(fp, 3.9f, 3.9f, 0.95f, 8, cream);
                b.AddCylinder(fp + new Vector3(0f, 0.72f, 0f), 3.35f, 3.35f, 0.16f, 8, water, uvX: 0.76f, aoBot: 0.92f, aoTop: 1.0f);
                b.AddCylinder(fp + new Vector3(0f, 0.8f, 0f), 0.72f, 0.56f, 2.2f, 8, stone);
                b.AddCylinder(fp + new Vector3(0f, 2.8f, 0f), 1.45f, 1.45f, 0.32f, 8, cream);
            }
            AddBoxCollider(cols, "Col_Fountain", fp + new Vector3(0f, 0.9f, 0f), new Vector3(5.6f, 1.8f, 5.6f));
        }

        private void BuildHarborProps(MeshBuilder b)
        {
            Color wood = new Color(0.46f, 0.30f, 0.18f);
            Color woodCrate = new Color(0.60f, 0.44f, 0.26f);
            Color[] stallCols =
            {
                new Color(0.76f, 0.24f, 0.20f),
                new Color(0.16f, 0.40f, 0.62f),
                new Color(0.20f, 0.48f, 0.32f),
                new Color(0.78f, 0.54f, 0.18f)
            };

            // 4 Colorful coastal market stalls along quay promenade
            float[] stallXs = { -36f, -12f, 14f, 40f };
            for (int i = 0; i < stallXs.Length; i++)
            {
                Vector3 sp = new Vector3(stallXs[i], CoastalWorldMath.QuayY, -2.5f);
                b.AddOrientedBox(sp + new Vector3(0f, 0.55f, 0f), new Vector3(3.4f, 1.1f, 1.5f), Quaternion.identity, wood);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        b.AddOrientedBox(sp + new Vector3(sx * 1.55f, 1.55f, sz * 0.65f), new Vector3(0.14f, 3.1f, 0.14f), Quaternion.identity, wood);
                b.AddOrientedBox(sp + new Vector3(0f, 3.0f, 0f), new Vector3(3.8f, 0.16f, 2.2f), Quaternion.Euler(14f, 0f, 0f), stallCols[i]);
                b.AddOrientedBox(sp + new Vector3(-0.9f, 1.28f, 0f), new Vector3(0.75f, 0.45f, 0.70f), Quaternion.identity, woodCrate);
                b.AddOrientedBox(sp + new Vector3(0.85f, 1.24f, 0.1f), new Vector3(0.68f, 0.38f, 0.68f), Quaternion.identity, stallCols[(i + 2) % 4]);
            }

            // Crates & barrels beside main pier entrance & market pier
            Vector3[] crateSpots =
            {
                new Vector3(-28.5f, CoastalWorldMath.QuayY, -10.2f),
                new Vector3(-27.2f, CoastalWorldMath.QuayY, -10.0f),
                new Vector3(23.5f, CoastalWorldMath.QuayY, -10.2f),
                new Vector3(32.5f, CoastalWorldMath.QuayY, -10.0f)
            };
            foreach (Vector3 p in crateSpots)
            {
                b.AddOrientedBox(p + new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.9f), Quaternion.Euler(0f, 18f, 0f), woodCrate);
                b.AddCylinder(p + new Vector3(1.1f, 0f, 0.3f), 0.36f, 0.36f, 0.95f, 8, wood);
            }

            // Only emit procedural lamp posts if lamp_classic.glb wasn't wired
            if (lampClassicPrefab == null)
            {
                for (float x = -54f; x <= 58f; x += 18f)
                    AddLanternPost(b, new Vector3(x, CoastalWorldMath.QuayY, -9.8f), 3.6f);
            }

            // Spawn real sculpted GLB trees, palms, classic lamps, benches, planters & fountain!
            SpawnRealGlbPropsAndTrees();
        }

        private static void AddLanternPost(MeshBuilder b, Vector3 basePos, float height)
        {
            Color iron = new Color(0.16f, 0.19f, 0.24f);
            Color glow = new Color(1.0f, 0.84f, 0.44f);
            b.AddCylinder(basePos, 0.14f, 0.08f, height, 6, iron);
            b.AddOrientedBox(basePos + new Vector3(0f, height + 0.25f, 0f), new Vector3(0.42f, 0.52f, 0.42f), Quaternion.identity, glow, uvX: 0.84f, aoBot: 0.95f, aoTop: 1.0f);
            b.AddPyramidRoof(basePos + new Vector3(0f, height + 0.52f, 0f), 0.34f, 0.30f, Quaternion.identity, iron);
        }

        private void SpawnRealGlbPropsAndTrees()
        {
            var glbRoot = new GameObject("Coastal_GLB_PropsAndFlora").transform;
            glbRoot.SetParent(transform, false);
            var matCache = new Dictionary<Material, Material>();

            // 1. Real sculpted Fountain centerpiece in Campanile Piazza
            if (fountainPrefab != null)
                SpawnGroundedGlb(fountainPrefab, glbRoot, "Piazza_Fountain", new Vector3(0f, CoastalWorldMath.PiazzaY, 82f), 0f, 2.75f, matCache, castShadows: true);

            // 2. Real classic coastal lantern posts along Quay, Old Town & Piazza
            if (lampClassicPrefab != null)
            {
                for (float x = -54f; x <= 58f; x += 18f)
                    SpawnGroundedGlb(lampClassicPrefab, glbRoot, $"Lamp_Q_{x:F0}", new Vector3(x, CoastalWorldMath.QuayY, -9.8f), 0f, 4.1f, matCache, castShadows: false);
                for (float z = 30f; z <= 58f; z += 14f)
                {
                    SpawnGroundedGlb(lampClassicPrefab, glbRoot, $"Lamp_OTW_{z:F0}", new Vector3(-7.6f, CoastalWorldMath.OldTownY, z), 90f, 3.8f, matCache, castShadows: false);
                    SpawnGroundedGlb(lampClassicPrefab, glbRoot, $"Lamp_OTE_{z:F0}", new Vector3(7.6f, CoastalWorldMath.OldTownY, z), -90f, 3.8f, matCache, castShadows: false);
                }
                for (int a = 0; a < 6; a++)
                {
                    float ang = a * Mathf.PI / 3f + 0.5f;
                    SpawnGroundedGlb(lampClassicPrefab, glbRoot, $"Lamp_PZ_{a}", new Vector3(Mathf.Cos(ang) * 14f, CoastalWorldMath.PiazzaY, 89f + Mathf.Sin(ang) * 12f), 0f, 4.0f, matCache, castShadows: false);
                }
            }

            // 3. Park benches & round stone planters along promenade & Piazza!
            if (benchParkPrefab != null)
            {
                float[] bx = { -48f, -18f, 6f, 34f, 50f };
                for (int i = 0; i < bx.Length; i++)
                    SpawnGroundedGlb(benchParkPrefab, glbRoot, $"Bench_Q_{i}", new Vector3(bx[i], CoastalWorldMath.QuayY, -7.8f), 180f, 0.95f, matCache, castShadows: true);
                SpawnGroundedGlb(benchParkPrefab, glbRoot, "Bench_PZ_W", new Vector3(-8.5f, CoastalWorldMath.PiazzaY, 82f), 90f, 0.95f, matCache, castShadows: true);
                SpawnGroundedGlb(benchParkPrefab, glbRoot, "Bench_PZ_E", new Vector3(8.5f, CoastalWorldMath.PiazzaY, 82f), -90f, 0.95f, matCache, castShadows: true);
            }
            if (planterRoundPrefab != null)
            {
                float[] px = { -55f, -33f, -14f, 16f, 38f, 55f };
                for (int i = 0; i < px.Length; i++)
                    SpawnGroundedGlb(planterRoundPrefab, glbRoot, $"Planter_Q_{i}", new Vector3(px[i], CoastalWorldMath.QuayY, -1.2f), i * 37f, 1.35f, matCache, castShadows: false);
                SpawnGroundedGlb(planterRoundPrefab, glbRoot, "Planter_PZ_SW", new Vector3(-11f, CoastalWorldMath.PiazzaY, 76f), 12f, 1.45f, matCache, castShadows: false);
                SpawnGroundedGlb(planterRoundPrefab, glbRoot, "Planter_PZ_SE", new Vector3(11f, CoastalWorldMath.PiazzaY, 76f), 42f, 1.45f, matCache, castShadows: false);
            }

            // 4. Real sculpted Date Palms (date_palm.glb) along Quay, Beach & Islands!
            if (datePalmPrefab != null)
            {
                Vector2[] palmSpots =
                {
                    new Vector2(-50f, -5.8f), new Vector2(-32f, -5.8f), new Vector2(-2f, -5.8f), new Vector2(20f, -5.8f), new Vector2(52f, -5.8f),
                    new Vector2(-92f, -8f), new Vector2(-104f, -4f), new Vector2(-115f, -10f), new Vector2(-96f, 8f),
                    new Vector2(6f, -106f), new Vector2(24f, -110f), new Vector2(-96f, -128f), new Vector2(114f, -128f)
                };
                for (int i = 0; i < palmSpots.Length; i++)
                {
                    float x = palmSpots[i].x, z = palmSpots[i].y;
                    float y = CoastalWorldMath.SampleHeight(x, z);
                    if (y < 0.25f) continue;
                    SpawnGroundedGlb(datePalmPrefab, glbRoot, $"DatePalm_{i}", new Vector3(x, y - 0.12f, z), i * 53f, 7.6f + (i % 3) * 1.4f, matCache, castShadows: true);
                }
            }

            // 5. Real lush Elm & Oak Trees (elm_tree.glb / oak_tree.glb) across Piazza, Hills, Headlands & Pine Island!
            int seed = 1337;
            float Rand01() { seed = seed * 1664525 + 1013904223; return ((seed >> 8) & 0xFFFF) / 65535f; }

            Vector2[] heroTrees =
            {
                new Vector2(-14f, 82f), new Vector2(14f, 82f), new Vector2(-16f, 99f), new Vector2(16f, 99f),
                new Vector2(-46f, 67f), new Vector2(46f, 67f), new Vector2(-59f, 36f), new Vector2(61f, 36f),
                new Vector2(100f, -18f), new Vector2(124f, -18f), new Vector2(-124f, -20f)
            };
            for (int i = 0; i < heroTrees.Length; i++)
            {
                GameObject pf = (i % 2 == 0) ? (elmTreePrefab ?? oakTreePrefab) : (oakTreePrefab ?? elmTreePrefab);
                if (pf == null) continue;
                float y = CoastalWorldMath.SampleHeight(heroTrees[i].x, heroTrees[i].y);
                SpawnGroundedGlb(pf, glbRoot, $"TownTree_{i}", new Vector3(heroTrees[i].x, y - 0.18f, heroTrees[i].y), i * 71f, 7.2f + Rand01() * 2.8f, matCache, castShadows: true);
            }

            for (int i = 0; i < 42; i++)
            {
                float x, z;
                if (i < 9)
                {
                    float a = Rand01() * Mathf.PI * 2f;
                    float r = 4f + Rand01() * 22f;
                    x = 18f + Mathf.Cos(a) * r;
                    z = -122f + Mathf.Sin(a) * r;
                }
                else
                {
                    x = Mathf.Lerp(-205f, 205f, Rand01());
                    z = Mathf.Lerp(120f, 245f, Rand01());
                }
                float y = CoastalWorldMath.SampleHeight(x, z);
                if (y < 1.2f || y > 46f) continue;
                GameObject pf = (i % 3 == 0) ? (oakTreePrefab ?? elmTreePrefab) : (elmTreePrefab ?? oakTreePrefab);
                if (pf == null) continue;
                SpawnGroundedGlb(pf, glbRoot, $"HillTree_{i}", new Vector3(x, y - 0.25f, z), Rand01() * 360f, 8.2f + Rand01() * 4.2f, matCache, castShadows: false);
            }
        }

        private static void SpawnGroundedGlb(GameObject prefab, Transform parent, string name,
            Vector3 worldPos, float yawDeg, float targetHeight, Dictionary<Material, Material> matCache, bool castShadows)
        {
            var go = Instantiate(prefab, parent);
            go.name = name;
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            AssetGroundingUtility.FitHeightAndGround(go, targetHeight, worldPos.y);
            AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(go, null, Color.white, 0f, false, matCache);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null && mats[m].HasProperty("_Smoothness"))
                        mats[m].SetFloat("_Smoothness", Mathf.Min(mats[m].GetFloat("_Smoothness"), 0.22f));
                }
            }
        }

        private void BuildVegetation(MeshBuilder v)
        {
            // Keep CoastalVegetation.shader strictly for lush, low, swaying meadow grass blades rooted flush on terrain!
            Color grass = new Color(0.32f, 0.48f, 0.20f);
            int seed = 4099;
            float Rand01() { seed = seed * 1664525 + 1013904223; return ((seed >> 8) & 0xFFFF) / 65535f; }

            for (int i = 0; i < 160; i++)
            {
                float x = Mathf.Lerp(-170f, 170f, Rand01());
                float z = Mathf.Lerp(-32f, 185f, Rand01());
                CoastalPathSample pm = CoastalWorldMath.SamplePathMask(x, z);
                if (pm.Cobble > 0.20f || pm.Plaza > 0.20f) continue;
                float y = CoastalWorldMath.SampleHeight(x, z);
                if (y < 2.2f || y > 36f) continue;
                Vector3 gp = new Vector3(x, y - 0.05f, z);
                float h = 0.55f + Rand01() * 0.48f;
                float w = 0.22f;
                for (int b = 0; b < 2; b++)
                {
                    float a = b * 1.15f + Rand01();
                    Vector3 dx = new Vector3(Mathf.Cos(a) * w, 0f, Mathf.Sin(a) * w);
                    v.AddTri(gp - dx, gp + dx, gp + new Vector3(0.06f, h, -0.04f), Vector3.up,
                        new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 1), grass);
                }
            }
        }

        private void BuildBoats()
        {
            // 1. Drivable Hero Wooden Adventure Sailboat moored beside Main Pier!
            heroBoat = SpawnSailboat("Sailboat_Hero",
                new Vector3(CoastalWorldMath.HeroBoatX, CoastalWorldMath.SeaLevel, CoastalWorldMath.HeroBoatZ),
                CoastalWorldMath.HeroBoatYawDeg, isHero: true, hullColor: new Color(0.94f, 0.90f, 0.82f), trimColor: new Color(0.76f, 0.22f, 0.18f));

            // 2. Two bobbing wooden harbor fishing boats near Market Pier & cove!
            SpawnSailboat("FishingBoat_A", new Vector3(34.5f, CoastalWorldMath.SeaLevel, -25.0f), 118f, isHero: false,
                hullColor: new Color(0.18f, 0.44f, 0.66f), trimColor: new Color(0.94f, 0.92f, 0.88f));
            SpawnSailboat("FishingBoat_B", new Vector3(19.5f, CoastalWorldMath.SeaLevel, -31.5f), -138f, isHero: false,
                hullColor: new Color(0.84f, 0.58f, 0.22f), trimColor: new Color(0.32f, 0.20f, 0.12f));
        }

        private BoatController SpawnSailboat(string name, Vector3 pos, float yawDeg, bool isHero, Color hullColor, Color trimColor)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Color wood = new Color(0.46f, 0.30f, 0.18f);
            Color sailCream = new Color(0.98f, 0.95f, 0.88f);
            Color lanternGlow = new Color(1.0f, 0.84f, 0.44f);

            var hb = new MeshBuilder();
            // Tapered wooden hull + keel + bow + gunwale trim + deck bench
            hb.AddOrientedBox(new Vector3(0f, 0.35f, 0f), new Vector3(2.45f, 0.85f, 4.4f), Quaternion.identity, hullColor);
            hb.AddOrientedBox(new Vector3(0f, 0.38f, 2.55f), new Vector3(1.55f, 0.82f, 1.5f), Quaternion.Euler(0f, 45f, 0f), hullColor);
            hb.AddOrientedBox(new Vector3(0f, 0.35f, -2.35f), new Vector3(2.15f, 0.78f, 0.8f), Quaternion.identity, hullColor);
            hb.AddOrientedBox(new Vector3(0f, 0.84f, 0f), new Vector3(2.60f, 0.16f, 4.6f), Quaternion.identity, trimColor);
            hb.AddOrientedBox(new Vector3(0f, 0.65f, 0f), new Vector3(2.22f, 0.16f, 4.1f), Quaternion.identity, wood);
            hb.AddOrientedBox(new Vector3(0f, 0.86f, -1.6f), new Vector3(2.1f, 0.36f, 0.75f), Quaternion.identity, wood);
            if (isHero)
            {
                // Mast + yardarm + warm bow lantern!
                hb.AddCylinder(new Vector3(0f, 0.7f, 0.45f), 0.12f, 0.08f, 6.4f, 7, wood);
                hb.AddOrientedBox(new Vector3(0f, 6.2f, 0.45f), new Vector3(0.10f, 0.10f, 3.8f), Quaternion.Euler(0f, 90f, 0f), wood);
                hb.AddOrientedBox(new Vector3(0f, 1.4f, 3.3f), new Vector3(0.28f, 0.38f, 0.28f), Quaternion.identity, lanternGlow, uvX: 0.86f, aoBot: 0.95f, aoTop: 1.0f);
            }

            var hullGo = new GameObject("HullMesh");
            hullGo.transform.SetParent(root.transform, false);
            hullGo.AddComponent<MeshFilter>().sharedMesh = hb.ToMesh($"{name}_Hull");
            hullGo.AddComponent<MeshRenderer>().sharedMaterial = ArchMaterial;

            Transform sailTf = null;
            if (isHero)
            {
                var sb = new MeshBuilder();
                // Billowing curved cream mainsail!
                Vector3 tl = new Vector3(-1.75f, 6.1f, 0.55f);
                Vector3 tr = new Vector3( 1.75f, 6.1f, 0.55f);
                Vector3 ml = new Vector3(-1.95f, 4.1f, 1.15f);
                Vector3 mr = new Vector3( 1.95f, 4.1f, 1.15f);
                Vector3 bl = new Vector3(-1.65f, 2.2f, 0.65f);
                Vector3 br = new Vector3( 1.65f, 2.2f, 0.65f);
                Vector2 u = new Vector2(0.1f, 0.88f);
                sb.AddQuad(tl, tr, mr, ml, Vector3.forward, u, u, u, u, sailCream);
                sb.AddQuad(tr, tl, ml, mr, Vector3.back, u, u, u, u, sailCream);
                sb.AddQuad(ml, mr, br, bl, Vector3.forward, u, u, u, u, sailCream);
                sb.AddQuad(mr, ml, bl, br, Vector3.back, u, u, u, u, sailCream);
                var sailGo = new GameObject("Mainsail");
                sailGo.transform.SetParent(root.transform, false);
                sailGo.AddComponent<MeshFilter>().sharedMesh = sb.ToMesh($"{name}_Sail");
                sailGo.AddComponent<MeshRenderer>().sharedMaterial = ArchMaterial;
                sailTf = sailGo.transform;
            }

            var seat = new GameObject("HelmSeat").transform;
            seat.SetParent(root.transform, false);
            seat.localPosition = new Vector3(0f, 1.15f, -1.15f);

            var bc = root.AddComponent<BoatController>();
            bc.Configure(!isHero, seat, sailTf, yawDeg);
            return bc;
        }

        private void BuildLivingDetails()
        {
            // 2 soaring stylized white seagulls circling the harbor & Campanile!
            Color white = new Color(0.98f, 0.98f, 0.96f);
            Color gold = new Color(1.0f, 0.86f, 0.42f);
            for (int i = 0; i < 2; i++)
            {
                var gb = new MeshBuilder();
                Vector2 u = new Vector2(0.1f, 0.95f);
                gb.AddTri(new Vector3(0, 0, 0.35f), new Vector3(-1.35f, 0.25f, -0.15f), new Vector3(0, 0, -0.25f), Vector3.up, u, u, u, white);
                gb.AddTri(new Vector3(0, 0, -0.25f), new Vector3(1.35f, 0.25f, -0.15f), new Vector3(0, 0, 0.35f), Vector3.up, u, u, u, white);
                var gGo = new GameObject($"Seagull_{i}");
                gGo.transform.SetParent(transform, false);
                gGo.AddComponent<MeshFilter>().sharedMesh = gb.ToMesh($"Mesh_Seagull_{i}");
                var mr = gGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ArchMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                _seagulls.Add(gGo.transform);
            }

            // 8 gently drifting warm golden harbor fireflies / sun motes
            var mb = new MeshBuilder();
            mb.AddCanopyPuff(Vector3.zero, 0.14f, 0.14f, 0.14f, gold, 0.9f, 1.0f);
            for (int i = 0; i < mb.Uvs.Count; i++) mb.Uvs[i] = new Vector2(0.9f, 1.0f);
            Mesh moteMesh = mb.ToMesh("Mesh_SunMote");
            Vector3[] bases =
            {
                new Vector3(-34f, 4.2f, -6f), new Vector3(-20f, 3.8f, -18f),
                new Vector3(-6f, 4.6f, -4f), new Vector3(18f, 4.4f, -8f),
                new Vector3(0f, 8.6f, 38f), new Vector3(-14f, 14.5f, 84f),
                new Vector3(12f, 14.2f, 88f), new Vector3(106f, 20.5f, -24f)
            };
            for (int i = 0; i < bases.Length; i++)
            {
                var mGo = new GameObject($"AmbientMote_{i}");
                mGo.transform.SetParent(transform, false);
                mGo.transform.position = bases[i];
                mGo.AddComponent<MeshFilter>().sharedMesh = moteMesh;
                var mr = mGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ArchMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                _motes.Add(mGo.transform);
                _moteBases.Add(bases[i]);
            }
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < _seagulls.Count; i++)
            {
                if (_seagulls[i] == null) continue;
                float r = i == 0 ? 44f : 58f;
                float spd = i == 0 ? 0.24f : -0.18f;
                float ang = t * spd + i * 2.1f;
                Vector3 center = i == 0 ? new Vector3(-4f, 36f, -12f) : new Vector3(45f, 42f, 25f);
                float x = center.x + Mathf.Cos(ang) * r;
                float z = center.z + Mathf.Sin(ang) * r;
                float y = center.y + Mathf.Sin(t * 0.9f + i) * 2.4f;
                _seagulls[i].position = new Vector3(x, y, z);
                float yaw = (-ang * Mathf.Rad2Deg) + (spd > 0f ? 90f : -90f);
                float bank = spd > 0f ? 14f : -14f;
                _seagulls[i].rotation = Quaternion.Euler(0f, yaw, bank);
            }

            for (int i = 0; i < _motes.Count; i++)
            {
                if (_motes[i] == null) continue;
                Vector3 b = _moteBases[i];
                _motes[i].position = b + new Vector3(Mathf.Sin(t * 0.7f + i) * 1.4f, Mathf.Sin(t * 1.1f + i * 1.7f) * 0.85f, Mathf.Cos(t * 0.55f + i) * 1.2f);
            }
        }
    }
}
