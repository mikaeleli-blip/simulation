using UnityEngine;
using UnityEngine.Rendering;

namespace Simulation.Map
{
    /// <summary>
    /// Boots the world map from code: loads the baked world, creates the sun, the map camera, the terrain and river
    /// renderers, the clock and the HUD. Lives on the "World" object in Assets/Scenes/World.unity.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class WorldBootstrap : MonoBehaviour
    {
        string error;

        void Awake()
        {
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
            WorldData world;
            try { world = WorldData.Load(); }
            catch (System.Exception e) { error = e.Message; Debug.LogException(e); return; }
            world.BindGlobals();
            Shader.SetGlobalFloat("_DayOfYear", 0);

            // sun: fixed cartographic light from the north-west, 38° above the horizon
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.shadowBias = 0.6f;
            sun.shadowNormalBias = 0.4f;
            sunGo.transform.rotation = Quaternion.Euler(38f, 150f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.5f, 0.58f);
            RenderSettings.fog = false;

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            if (!cam.TryGetComponent(out MapCamera mc)) mc = cam.gameObject.AddComponent<MapCamera>();
            mc.Focus = new Vector2(world.Width * 0.5f, world.Height * 0.5f);

            gameObject.AddComponent<GameClock>();
            gameObject.AddComponent<TerrainRenderer>();
            gameObject.AddComponent<RiverRenderer>();
            gameObject.AddComponent<WeatherSystem>();
            gameObject.AddComponent<CloudRenderer>();
            gameObject.AddComponent<SettlementSystem>();
            gameObject.AddComponent<SettlementLayer>();
            new GameObject("Realms").AddComponent<RealmLayer>();
            new GameObject("Roads").AddComponent<RoadLayer>();
            gameObject.AddComponent<MapHUD>();
        }

        void OnGUI()
        {
            if (error == null) return;
            GUI.color = Color.red;
            GUI.Label(new Rect(20, 20, Screen.width - 40, 200),
                "World failed to load: " + error + "\nRun Tools/build_world (see README) or check Assets/StreamingAssets/World.");
        }
    }
}
