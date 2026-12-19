using UnityEngine;
using UnityEngine.UI;

namespace SugarShack
{
    /// <summary>
    /// The 8-bit look: the world camera draws into a small render texture
    /// (about 256 pixels tall), which is scaled up to the screen with hard,
    /// unfiltered pixels and snapped to a 16-color palette with dithering.
    /// The HUD stays at full resolution on top.
    /// </summary>
    public class PixelRenderer : MonoBehaviour
    {
        public const int TargetHeight = 256;

        /// <summary>
        /// The 16-color palette shader is off until it's confirmed to compile on this
        /// project's render pipeline (it showed an all-pink screen). Press F9 in Play
        /// mode to try it; press again to turn it off.
        /// </summary>
        public static bool UsePaletteShader = false;

        Material paletteMaterial;

        Camera worldCam;
        RenderTexture rt;
        RawImage image;
        int lastW, lastH;

        public static PixelRenderer Create(Transform parent, Camera worldCamera)
        {
            var go = new GameObject("Pixel Renderer");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<PixelRenderer>();
            p.worldCam = worldCamera;
            p.Setup();
            return p;
        }

        void Setup()
        {
            // A camera that only clears the real screen; the world camera draws off-screen.
            var clear = new GameObject("Screen Clear").AddComponent<Camera>();
            clear.transform.SetParent(transform, false);
            clear.cullingMask = 0;
            clear.clearFlags = CameraClearFlags.SolidColor;
            clear.backgroundColor = Color.black;
            clear.depth = -100;

            var canvasGo = new GameObject("Pixel Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100; // behind the HUD

            var imgGo = new GameObject("World Image", typeof(RectTransform));
            imgGo.transform.SetParent(canvasGo.transform, false);
            var r = (RectTransform)imgGo.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            image = imgGo.AddComponent<RawImage>();
            image.raycastTarget = false;

            var shader = Resources.Load<Shader>("Shaders/PixelPalette");
            if (shader != null && shader.isSupported) paletteMaterial = new Material(shader);
            ApplyPalette();

            Rebuild();
        }

        void LateUpdate()
        {
            if (Screen.width != lastW || Screen.height != lastH) Rebuild();
            if (GameInput.PaletteTogglePressed())
            {
                UsePaletteShader = !UsePaletteShader;
                ApplyPalette();
            }
        }

        void ApplyPalette()
        {
            image.material = UsePaletteShader ? paletteMaterial : null;
            if (UsePaletteShader && paletteMaterial == null)
                Debug.LogWarning("[SugarShack] Palette shader could not load on this render pipeline.");
        }

        void Rebuild()
        {
            lastW = Mathf.Max(1, Screen.width);
            lastH = Mathf.Max(1, Screen.height);
            int h = Mathf.Min(TargetHeight, lastH);
            int w = Mathf.Max(1, Mathf.RoundToInt(h * (lastW / (float)lastH)));

            if (rt != null)
            {
                worldCam.targetTexture = null;
                rt.Release();
                Destroy(rt);
            }
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32)
            {
                name = "PixelWorld",
                filterMode = FilterMode.Point,
                antiAliasing = 1,
                useMipMap = false,
            };
            rt.Create();
            worldCam.targetTexture = rt;
            image.texture = rt;
        }

        /// <summary>Screen pixel position to render-texture pixel position (for raycasts).</summary>
        public Vector2 ScreenToRender(Vector2 screen) =>
            new Vector2(screen.x * rt.width / lastW, screen.y * rt.height / lastH);

        /// <summary>Render-texture position (from WorldToScreenPoint) back to screen pixels.</summary>
        public Vector2 RenderToScreen(Vector3 render) =>
            new Vector2(render.x * lastW / rt.width, render.y * lastH / rt.height);

        void OnDestroy()
        {
            if (rt != null)
            {
                if (worldCam != null) worldCam.targetTexture = null;
                rt.Release();
                Destroy(rt);
            }
        }
    }
}
