using UnityEngine;
using UnityEngine.Rendering;

namespace Simulation.Map
{
    /// <summary>
    /// Draws the whole 8192 × 4096 km world as a quadtree of identical grid patches. Each patch is displaced on the GPU
    /// from the heightmap (see WorldTerrain.shader); near patches are small and detailed, far ones large and coarse.
    /// Skirts hide the cracks between neighbouring levels.
    /// </summary>
    public sealed class TerrainRenderer : MonoBehaviour
    {
        public const int Quads = 64;
        public float SplitFactor = 2.4f;
        public float MinPatchKm = 16f;
        public bool CastShadows = true;

        Material material;
        Mesh patch;
        WorldData world;
        Camera cam;
        readonly Plane[] planes = new Plane[6];
        int drawn;
        public int PatchesDrawn => drawn;

        void Start()
        {
            world = WorldData.Current;
            var shader = Shader.Find("Simulation/WorldTerrain");
            if (shader == null) { Debug.LogError("[World] Shader Simulation/WorldTerrain not found."); enabled = false; return; }
            material = new Material(shader) { name = "WorldTerrain", enableInstancing = false };
            Shader.SetGlobalFloat("_PatchQuads", Quads);
            patch = BuildPatch(Quads);
        }

        void LateUpdate()
        {
            if (world == null || material == null) return;
            cam = Camera.main;
            if (cam == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            drawn = 0;
            float top = world.MaxDisplayKm(MapView.HeightScale) * (1f - MapView.Parchment) + 0.5f;
            float root = world.Height;   // 4096 km square roots
            for (float x = 0; x < world.Width; x += root)
                Visit(x, 0, root, top, cam.transform.position);
        }

        void Visit(float x0, float z0, float size, float top, Vector3 camPos)
        {
            var b = new Bounds(new Vector3(x0 + size * 0.5f, top * 0.5f - 0.5f, z0 + size * 0.5f), new Vector3(size, top + 1f, size));
            if (!GeometryUtility.TestPlanesAABB(planes, b)) return;
            float d = Mathf.Sqrt(b.SqrDistance(camPos));
            if (size > MinPatchKm && d < size * SplitFactor)
            {
                float h = size * 0.5f;
                Visit(x0, z0, h, top, camPos);
                Visit(x0 + h, z0, h, top, camPos);
                Visit(x0, z0 + h, h, top, camPos);
                Visit(x0 + h, z0 + h, h, top, camPos);
                return;
            }
            var rp = new RenderParams(material)
            {
                worldBounds = b,
                shadowCastingMode = CastShadows && MapView.Parchment < 0.99f ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
                layer = gameObject.layer
            };
            Graphics.RenderMesh(rp, patch, 0, Matrix4x4.TRS(new Vector3(x0, 0f, z0), Quaternion.identity, new Vector3(size, 1f, size)));
            drawn++;
        }

        /// <summary>
        /// Unit grid in x/z (0..1). Vertex y is a flag: 0 = surface, 1 = skirt (dropped below the surface in the shader).
        /// </summary>
        static Mesh BuildPatch(int n)
        {
            int side = n + 1;
            var verts = new System.Collections.Generic.List<Vector3>(side * side + side * 4);
            var tris = new System.Collections.Generic.List<int>(n * n * 6 + n * 24);
            for (int z = 0; z <= n; z++)
                for (int x = 0; x <= n; x++)
                    verts.Add(new Vector3(x / (float)n, 0f, z / (float)n));
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int a = z * side + x, b = a + 1, c = a + side, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(b);
                }
            // skirts along the four edges
            void Skirt(System.Func<int, int> edgeIndex)
            {
                int start = verts.Count;
                for (int i = 0; i <= n; i++)
                {
                    var v = verts[edgeIndex(i)];
                    verts.Add(new Vector3(v.x, 1f, v.z));
                }
                for (int i = 0; i < n; i++)
                {
                    int e0 = edgeIndex(i), e1 = edgeIndex(i + 1), s0 = start + i, s1 = start + i + 1;
                    tris.Add(e0); tris.Add(s0); tris.Add(s1);
                    tris.Add(e0); tris.Add(s1); tris.Add(e1);
                }
            }
            Skirt(i => i);                       // south edge
            Skirt(i => n * side + i);            // north edge
            Skirt(i => i * side);                // west edge
            Skirt(i => i * side + n);            // east edge
            var m = new Mesh { name = "TerrainPatch", indexFormat = IndexFormat.UInt16 };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.bounds = new Bounds(new Vector3(0.5f, 0f, 0.5f), new Vector3(1f, 20000f, 1f));
            m.UploadMeshData(true);
            return m;
        }
    }
}
