using UnityEngine;
using UnityEngine.Rendering;

namespace Simulation.Map
{
    /// <summary>
    /// Draws the cloud layer: one sheet over the whole world at cloud height, shaded from the live weather
    /// (see WorldClouds.shader). Hidden up close (you are under the clouds, only their shadows show) and on the
    /// parchment map. C toggles clouds.
    /// </summary>
    public sealed class CloudRenderer : MonoBehaviour
    {
        Material material;
        Mesh sheet;

        void Start()
        {
            var shader = Shader.Find("Simulation/WorldClouds");
            if (shader == null) { Debug.LogError("[Clouds] Shader Simulation/WorldClouds not found."); enabled = false; return; }
            material = new Material(shader) { name = "WorldClouds" };
            var w = WorldData.Current;
            if (w == null) { enabled = false; return; }
            sheet = new Mesh { name = "CloudSheet" };
            // a grid rather than one quad, so the sheet stays well-behaved when seen at a low angle
            const int N = 16;
            var v = new Vector3[(N + 1) * (N + 1)];
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                    v[j * (N + 1) + i] = new Vector3(w.Width * i / (float)N, 0f, w.Height * j / (float)N);
            var t = new int[N * N * 6];
            int k = 0;
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int a = j * (N + 1) + i;
                    t[k++] = a; t[k++] = a + N + 1; t[k++] = a + 1;
                    t[k++] = a + 1; t[k++] = a + N + 1; t[k++] = a + N + 2;
                }
            sheet.vertices = v;
            sheet.triangles = t;
            sheet.bounds = new Bounds(new Vector3(w.Width * 0.5f, 20f, w.Height * 0.5f), new Vector3(w.Width, 60f, w.Height));
        }

        void LateUpdate()
        {
            var ws = WeatherSystem.Instance;
            if (ws == null || !ws.Ready || material == null) return;
            if (Shader.GetGlobalFloat("_CloudLayer") <= 0.002f) return;
            var rp = new RenderParams(material)
            {
                worldBounds = sheet.bounds,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
            Graphics.RenderMesh(rp, sheet, 0, Matrix4x4.identity);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (sheet != null) Destroy(sheet);
        }
    }
}
