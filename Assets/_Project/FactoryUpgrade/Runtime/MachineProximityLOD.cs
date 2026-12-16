using System.Collections.Generic;
using CNC.DigitalTwin;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>每隔一段时间按车间遮挡与相机距离调整设备细节，降低远处机械动画的更新开销。</summary>
    public class MachineProximityLOD : MonoBehaviour
    {
        public Camera targetCamera;
        public float fullDetailDistance = 58f;
        public float midDetailDistance = 132f;

        private readonly List<IFactoryMachineUnit> _units = new List<IFactoryMachineUnit>(16);
        private float _timer;

        private void Start()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            RefreshUnitList();
        }

        public void RefreshUnitList()
        {
            _units.Clear();
            foreach (var mb in FindObjectsOfType<MonoBehaviour>(true))
            {
                if (mb is IFactoryMachineUnit u && u.MachineRoot != null)
                    _units.Add(u);
            }
        }

        private void Update()
        {
            _timer += Time.unscaledDeltaTime;
            if (_timer < 0.25f) return;
            _timer = 0f;

            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            var sim = SimulationState.Instance;
            int focusedStation = sim != null ? sim.Interaction.TrainingStation : -1;
            int journeyStation = sim != null ? sim.Interaction.JourneyStation : -1;

            bool roofOpen = CameraRigManager.Instance != null && CameraRigManager.Instance.IsRoofCutaway;
            Vector3 camPos = targetCamera.transform.position;
            bool camStrictlyInHall1 = !roofOpen && camPos.z < 305f && camPos.y < 26f;
            bool camStrictlyInHall2 = !roofOpen && camPos.z > 342f && camPos.y < 20f;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u == null || u.MachineRoot == null) continue;

                // 当前实训设备、追踪工位和即将到达的工位保留完整细节
                if (u.StationIndex == focusedStation ||
                    (journeyStation >= 0 && (u.StationIndex == journeyStation || u.StationIndex == journeyStation + 1)))
                {
                    u.ApplyDistanceLod(0);
                    continue;
                }

                // 屋顶关闭且相机位于室内时，另一车间可按遮挡处理
                float uz = u.MachineRoot.position.z;
                if ((camStrictlyInHall1 && uz > 350f) || (camStrictlyInHall2 && uz < 290f))
                {
                    u.ApplyDistanceLod(2);
                    continue;
                }

                float dist = Vector3.Distance(camPos, u.MachineRoot.position);
                int tier = dist <= fullDetailDistance ? 0 : (dist <= midDetailDistance ? 1 : 2);
                u.ApplyDistanceLod(tier);
            }
        }
    }
}
