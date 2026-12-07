using UnityEngine;

namespace BelowTheFlame.Story
{
    /// <summary>
    /// 컷신 구간마다 안개·주변광을 바꾼다. Timeline Animation 트랙으로 아래 값들을 키프레임하면
    /// 매 프레임 RenderSettings에 반영된다 (RenderSettings는 Timeline에서 직접 못 건드려서 대신 받는 역할).
    /// 꺼지면 씬 원래 값으로 돌려 둔다.
    /// </summary>
    [ExecuteAlways]
    public class CutsceneAtmosphere : MonoBehaviour
    {
        public Color fogColor = new Color(0.95f, 0.62f, 0.5f);
        [Min(0f)] public float fogDensity = 0.01f;
        public Color ambientColor = new Color(0.8f, 0.6f, 0.55f);
        [Tooltip("켜면 스카이박스(하늘)를 그리고, 끄면 하늘 대신 안개색으로 배경을 채운다 (지하 구간용)")]
        public bool showSky = true;

        private bool saved;
        private Camera cam;
        private CameraClearFlags clear0;
        private Color background0;
        private bool fog0;
        private FogMode mode0;
        private Color fogColor0, ambient0;
        private float density0;
        private UnityEngine.Rendering.AmbientMode ambientMode0;

        private void OnEnable()
        {
            fog0 = RenderSettings.fog; mode0 = RenderSettings.fogMode; fogColor0 = RenderSettings.fogColor;
            density0 = RenderSettings.fogDensity; ambient0 = RenderSettings.ambientLight; ambientMode0 = RenderSettings.ambientMode;
            saved = true;
        }

        private void LateUpdate()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambientColor;

            if (cam == null)
            {
                cam = Camera.main;
                if (cam == null) return;
                clear0 = cam.clearFlags; background0 = cam.backgroundColor;
            }
            cam.clearFlags = showSky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = fogColor;
        }

        private void OnDisable()
        {
            if (!saved) return;
            RenderSettings.fog = fog0; RenderSettings.fogMode = mode0; RenderSettings.fogColor = fogColor0;
            RenderSettings.fogDensity = density0; RenderSettings.ambientLight = ambient0; RenderSettings.ambientMode = ambientMode0;
            if (cam != null) { cam.clearFlags = clear0; cam.backgroundColor = background0; cam = null; }
        }
    }
}
