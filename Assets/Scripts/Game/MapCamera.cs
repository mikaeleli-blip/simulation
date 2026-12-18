using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Simulation.Map
{
    public enum MapMode { Auto, Terrain, Parchment }

    /// <summary>
    /// Strategy-map camera. Orbits a focus point on the ground; tilts down to a near-top-down view as you zoom out,
    /// and the terrain fades into the parchment map at continental zoom.
    ///  Pan: WASD / arrows / right-drag (Shift = faster) · Zoom: wheel (towards cursor), +/- · Rotate: Q/E or middle-drag
    ///  Home: whole world · R: north up
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MapCamera : MonoBehaviour
    {
        public Vector2 Focus = new Vector2(4700, 2300);   // km
        public float Distance = 6500f;                    // km from focus
        public float Yaw;
        public MapMode Mode = MapMode.Auto;

        public const float MinDistance = 5f, MaxDistance = 7800f;
        /// <summary>Camera distance from its focus this frame (km), for other systems.</summary>
        public static float CurrentDistance = 6500f;
        public const float ParchmentStart = 2300f, ParchmentEnd = 4300f;

        Camera cam;
        WorldData world;
        float focusY, targetDistance;
        bool dragging; Vector3 dragAnchor;
        bool rotating; float rotateStartX, rotateStartYaw;
        float parchment;

        public Camera Cam => cam;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.095f, 0.08f);
            targetDistance = Distance;
        }

        void Start() { world = WorldData.Current; Apply(true); }

        public void ShowWholeWorld()
        {
            if (world == null) return;
            Focus = new Vector2(world.Width * 0.5f, world.Height * 0.5f);
            targetDistance = 6500f; Yaw = 0;
        }

        public void LookAt(Vector2 km, float distance)
        {
            Focus = km; targetDistance = Mathf.Clamp(distance, MinDistance, MaxDistance);
        }

        void Update()
        {
            if (world == null) { world = WorldData.Current; if (world == null) return; }
            float dt = Time.unscaledDeltaTime;
            bool keys = !MapHUD.Typing;
            bool overUI = MapHUD.PointerOverHud(Input.mousePosition);

            // ---------------- zoom (towards the point under the cursor)
            float wheel = Input.mouseScrollDelta.y;
            if (keys && (Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.Plus) || Input.GetKey(KeyCode.KeypadPlus) || Input.GetKey(KeyCode.PageUp))) wheel += 6f * dt;
            if (keys && (Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus) || Input.GetKey(KeyCode.PageDown))) wheel -= 6f * dt;
            if (Mathf.Abs(wheel) > 0.0001f && !overUI)
            {
                bool haveAnchor = MouseGround(out Vector3 before);
                targetDistance = Mathf.Clamp(targetDistance * Mathf.Exp(-wheel * 0.18f), MinDistance, MaxDistance);
                Distance = targetDistance;     // apply immediately so the cursor anchor stays put
                Apply(false);
                if (haveAnchor && MouseGround(out Vector3 after))
                {
                    Focus += new Vector2(before.x - after.x, before.z - after.z);
                    ClampFocus();
                    Apply(false);
                }
            }

            // ---------------- keyboard pan / rotate
            if (keys)
            {
                Vector2 move = Vector2.zero;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1;
                if (move != Vector2.zero)
                {
                    float speed = Distance * 0.9f * (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 3f : 1f);
                    float yr = Yaw * Mathf.Deg2Rad;
                    Vector2 fwd = new Vector2(Mathf.Sin(yr), Mathf.Cos(yr)), right = new Vector2(fwd.y, -fwd.x);
                    Focus += (fwd * move.y + right * move.x).normalized * speed * dt;
                }
                if (Input.GetKey(KeyCode.Q)) Yaw -= 70f * dt;
                if (Input.GetKey(KeyCode.E)) Yaw += 70f * dt;
                if (Input.GetKeyDown(KeyCode.R)) Yaw = 0;
                if (Input.GetKeyDown(KeyCode.Home)) ShowWholeWorld();
                if (Input.GetKeyDown(KeyCode.P)) Mode = (MapMode)(((int)Mode + 1) % 3);
            }

            // ---------------- drag to pan (right mouse), drag to rotate (middle mouse)
            if (Input.GetMouseButtonDown(1) && !overUI && MouseGround(out dragAnchor)) dragging = true;
            if (Input.GetMouseButtonUp(1)) dragging = false;
            if (dragging)
            {
                Ray r = cam.ScreenPointToRay(Input.mousePosition);
                var plane = new Plane(Vector3.up, new Vector3(0, dragAnchor.y, 0));
                if (plane.Raycast(r, out float t))
                {
                    Vector3 p = r.GetPoint(t);
                    Focus += new Vector2(dragAnchor.x - p.x, dragAnchor.z - p.z);
                }
            }
            if (!overUI && Input.GetMouseButtonDown(2)) { rotating = true; rotateStartX = Input.mousePosition.x; rotateStartYaw = Yaw; }
            if (Input.GetMouseButtonUp(2)) rotating = false;
            if (rotating) Yaw = rotateStartYaw + (Input.mousePosition.x - rotateStartX) * 0.25f;

            Distance = Mathf.Lerp(Distance, targetDistance, 1f - Mathf.Exp(-12f * dt));
            ClampFocus();
            Apply(false);
        }

        void ClampFocus()
        {
            if (world == null) return;
            Focus.x = Mathf.Clamp(Focus.x, 0f, world.Width);
            Focus.y = Mathf.Clamp(Focus.y, 0f, world.Height);
        }

        /// <summary>Camera tilt: ~40° above the ground up close, straight down at continental zoom.</summary>
        public static float PitchFor(float distance)
        {
            float t = Mathf.InverseLerp(Mathf.Log(15f), Mathf.Log(3200f), Mathf.Log(Mathf.Max(1f, distance)));
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(38f, 89.5f, t);
        }

        void Apply(bool snap)
        {
            if (world == null) return;
            // parchment blend
            float target = Mode switch
            {
                MapMode.Terrain => 0f,
                MapMode.Parchment => 1f,
                _ => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ParchmentStart, ParchmentEnd, Distance))
            };
            parchment = snap ? target : Mathf.MoveTowards(parchment, target, Time.unscaledDeltaTime * 1.6f);
            MapView.Parchment = parchment;

            float groundY = world.DisplayY(Focus.x, Focus.y);
            focusY = snap ? groundY : Mathf.Lerp(focusY, groundY, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            float pitch = PitchFor(Distance);
            var rot = Quaternion.Euler(pitch, Yaw, 0f);
            Vector3 focusPos = new Vector3(Focus.x, focusY, Focus.y);
            Vector3 pos = focusPos + rot * new Vector3(0, 0, -Distance);
            // never dip into a mountain
            float minY = world.DisplayY(pos.x, pos.z) + 0.25f + Distance * 0.03f;
            if (pos.y < minY) pos.y = minY;
            transform.SetPositionAndRotation(pos, rot);
            cam.nearClipPlane = Mathf.Max(0.02f, Distance * 0.01f);
            cam.farClipPlane = Distance * 5f + 4000f;

            Shader.SetGlobalFloat("_ParchmentBlend", parchment);
            Shader.SetGlobalFloat("_HeightScale", MapView.HeightScale);
            Shader.SetGlobalFloat("_PixelAngle", 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height));
            Shader.SetGlobalFloat("_HazeDensity", 0.22f / (Distance * 2.2f + 40f));
            Shader.SetGlobalFloat("_CamDistance", Distance);
            CurrentDistance = Distance;

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                urp.shadowDistance = Mathf.Clamp(Distance * 3.2f, 40f, 5000f);
        }

        /// <summary>Ground point under the mouse cursor.</summary>
        public bool MouseGround(out Vector3 hit)
        {
            hit = default;
            if (world == null || cam == null) return false;
            return world.Raycast(cam.ScreenPointToRay(Input.mousePosition), out hit, cam.farClipPlane);
        }

        public bool ScreenGround(Vector2 screen, out Vector3 hit)
        {
            hit = default;
            if (world == null || cam == null) return false;
            return world.Raycast(cam.ScreenPointToRay(screen), out hit, cam.farClipPlane);
        }
    }
}
