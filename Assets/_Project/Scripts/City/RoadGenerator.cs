using System.Collections.Generic;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;

namespace Novara.City
{
    public sealed class RoadGenerator : MonoBehaviour
    {
        [Header("Materials (Optional — auto-created for URP if null)")]
        [SerializeField] private Material asphaltMaterial;
        [SerializeField] private Material sidewalkMaterial;
        [SerializeField] private Material markingsMaterial;

        [Header("Textures (Poly Haven CC0 PBR)")]
        [SerializeField] private Texture2D asphaltAlbedo;
        [SerializeField] private Texture2D asphaltNormal;
        [SerializeField] private Texture2D pavingAlbedo;
        [SerializeField] private Texture2D pavingNormal;

        [SerializeField] private List<Vector2> _sampledLoopCenterline = new List<Vector2>();
        private readonly List<Vector2> _sampledOuterRing = new List<Vector2>();
        private readonly List<List<Vector2>> _sampledTrafficRoutes = new List<List<Vector2>>();

        public IReadOnlyList<Vector2> SampledLoopCenterline => _sampledLoopCenterline;
        public IReadOnlyList<Vector2> SampledOuterRingCenterline => _sampledOuterRing;
        public IReadOnlyList<List<Vector2>> SampledTrafficRoutes => _sampledTrafficRoutes;
        public Mesh AsphaltMesh { get; private set; }
        public Mesh SidewalkMesh { get; private set; }
        public Mesh MarkingsMesh { get; private set; }

        public void Generate(CityLayoutData layout)
        {
            ClearChildren();
            EnsureMaterials();

            RoadNetworkMeshBundle bundle = RoadMeshDataBuilder.Build(layout);
            _sampledLoopCenterline.Clear();
            foreach (var pt in bundle.SampledLoopCenterline)
                _sampledLoopCenterline.Add(new Vector2(pt.X, pt.Y));

            _sampledOuterRing.Clear();
            foreach (var pt in bundle.SampledOuterRingCenterline)
                _sampledOuterRing.Add(new Vector2(pt.X, pt.Y));

            _sampledTrafficRoutes.Clear();
            foreach (var route in bundle.SampledTrafficRoutes)
            {
                var list = new List<Vector2>(route.Count);
                for (int i = 0; i < route.Count; i++)
                    list.Add(new Vector2(route[i].X, route[i].Y));
                _sampledTrafficRoutes.Add(list);
            }

            int roadLayer = LayerMask.NameToLayer("Road");
            if (roadLayer < 0) roadLayer = 0;
            int sidewalkLayer = LayerMask.NameToLayer("Sidewalk");
            if (sidewalkLayer < 0) sidewalkLayer = 0;

            AsphaltMesh = BuildChildMeshObject("RoadAsphalt", bundle.Asphalt, asphaltMaterial, true, roadLayer, false);
            SidewalkMesh = BuildChildMeshObject("RoadSidewalks", bundle.Sidewalks, sidewalkMaterial, true, sidewalkLayer, false);
            MarkingsMesh = BuildChildMeshObject("RoadMarkings", bundle.Markings, markingsMaterial, false, 0, false);
        }

        private void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        private void EnsureMaterials()
        {
            if (asphaltMaterial == null)
                asphaltMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                    "Mat_Novara_Asphalt", new Color(0.24f, 0.25f, 0.27f), 0.26f, 0.02f,
                    asphaltAlbedo, asphaltNormal, new Vector2(1.5f, 1.0f));

            if (sidewalkMaterial == null)
                sidewalkMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                    "Mat_Novara_Sidewalk", new Color(0.72f, 0.68f, 0.61f), 0.18f, 0f,
                    pavingAlbedo, pavingNormal, new Vector2(2f, 1f));

            if (markingsMaterial == null)
                markingsMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                    "Mat_Novara_RoadMarkings", new Color(0.95f, 0.93f, 0.84f), 0.14f, 0f);
        }

        private Mesh BuildChildMeshObject(string objName, GeneratedMeshData data, Material mat,
            bool addCollider, int layer, bool castShadows)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            go.layer = layer;
            go.isStatic = true;

            var mesh = new Mesh { name = objName };
            if (data.Vertices.Count > 65000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            var verts = new Vector3[data.Vertices.Count];
            var norms = new Vector3[data.Normals.Count];
            var uvs = new Vector2[data.UVs.Count];
            for (int i = 0; i < data.Vertices.Count; i++)
            {
                verts[i] = new Vector3(data.Vertices[i].X, data.Vertices[i].Y, data.Vertices[i].Z);
                norms[i] = new Vector3(data.Normals[i].X, data.Normals[i].Y, data.Normals[i].Z);
                uvs[i] = new Vector2(data.UVs[i].X, data.UVs[i].Y);
            }

            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = data.Triangles.ToArray();
            mesh.RecalculateBounds();

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            if (addCollider && data.Triangles.Count >= 3)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = false;
            }

            return mesh;
        }
    }
}
