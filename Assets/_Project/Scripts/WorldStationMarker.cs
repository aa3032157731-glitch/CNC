using TMPro;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace CNC.DigitalTwin
{
    /// <summary>工位空间铭牌。根据相机距离调节朝向、缩放与透明度。</summary>
    public class WorldStationMarker : MonoBehaviour
    {
        public static bool GlobalSuppress = false;

        public int stationIndex;
        public TextMeshProUGUI codeText;
        public TextMeshProUGUI nameText;
        public UIImage statusDot;
        public CanvasGroup canvasGroup;

        private Camera _cam;
        private float _nextSample;
        private bool _obscured;
        private Vector3 _baseScale = Vector3.one * 0.042f;

        private void Start()
        {
            _cam = Camera.main ?? (CameraRigManager.Instance != null ? CameraRigManager.Instance.mainCamera : null);
            _baseScale = transform.localScale;
        }

        private void LateUpdate()
        {
            var sim = SimulationState.Instance;
            if (canvasGroup != null)
            {
                bool visible = !GlobalSuppress && (sim == null || sim.showWorldMarkers);
                canvasGroup.alpha = visible ? 1f : 0f;
                if (!visible) return;
            }

            if (_cam == null) _cam = Camera.main ?? (CameraRigManager.Instance != null ? CameraRigManager.Instance.mainCamera : null);
            if (_cam == null) return;

            // 朝向当前相机
            transform.rotation = Quaternion.LookRotation(transform.position - _cam.transform.position, Vector3.up);

            // 补偿透视带来的文字缩小
            float dist = Vector3.Distance(_cam.transform.position, transform.position);
            if (Time.unscaledTime >= _nextSample)
            {
                _nextSample = Time.unscaledTime + .18f;
                var view = _cam.WorldToViewportPoint(transform.position);
                _obscured = view.z <= 0 || view.x < 0 || view.x > 1 || view.y < .07f || view.y > .93f ||
                    Physics.Linecast(_cam.transform.position, transform.position, 1, QueryTriggerInteraction.Ignore);
            }
            if (_obscured && canvasGroup) { canvasGroup.alpha = 0; return; }
            float factor = Mathf.Clamp(dist / 55f, 0.36f, 1.65f);
            transform.localScale = _baseScale * factor;

            // 过近或过远时平滑淡出
            if (canvasGroup != null)
            {
                float farAlpha = Mathf.Clamp01(1f - (dist - 155f) / 50f);
                float nearAlpha = Mathf.Clamp01((dist - 7f) / 7f);
                canvasGroup.alpha = farAlpha * nearAlpha;
            }

            if (statusDot != null && sim != null && stationIndex >= 0 && stationIndex < sim.stationRunning.Length)
            {
                bool run = sim.isRunning && sim.stationRunning[stationIndex];
                bool sel = sim.selectedStationIndex == stationIndex;
                statusDot.color = sel
                    ? IndustrialUITheme.Accent
                    : (run ? IndustrialUITheme.Normal : IndustrialUITheme.Warning);
            }
        }
    }
}
