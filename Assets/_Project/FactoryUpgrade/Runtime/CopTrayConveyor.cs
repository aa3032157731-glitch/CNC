using CNC.DigitalTwin;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>驱动细络联钉盘输送带。根据上游管纱产出更新缓冲量，再将供料系数传给络筒机。</summary>
    public class CopTrayConveyor : MonoBehaviour
    {
        public Vector3[] waypoints;
        public Transform[] copTrays;
        public MonoBehaviour upstreamUnitComponent;
        public MonoBehaviour downstreamUnitComponent;

        public float beltSpeedMetersPerSec = 3.6f;
        [Range(0f, 1f)] public float beltFillLevel = 1.0f;

        private IFactoryMachineUnit _upstream;
        private IFactoryMachineUnit _downstream;
        private float[] _cumLen;
        private float _totalLen;
        private float _phase;
        private bool _ready;

        private void Awake()
        {
            ResolveUnits();
            CachePath();
        }

        private void ResolveUnits()
        {
            _upstream = upstreamUnitComponent as IFactoryMachineUnit;
            _downstream = downstreamUnitComponent as IFactoryMachineUnit;
        }

        public void CachePath()
        {
            if (waypoints == null || waypoints.Length < 2) { _ready = false; return; }
            _cumLen = new float[waypoints.Length];
            _cumLen[0] = 0f;
            float acc = 0f;
            for (int i = 1; i < waypoints.Length; i++)
            {
                acc += Vector3.Distance(waypoints[i - 1], waypoints[i]);
                _cumLen[i] = acc;
            }
            _totalLen = Mathf.Max(0.1f, acc);
            _ready = true;
        }

        public void ApplyImmediate(float phase = 0.12f)
        {
            ResolveUnits();
            CachePath();
            _phase = phase;
            UpdateTrays();
        }

        private void Update()
        {
            if (!_ready) CachePath();
            if (!_ready) return;
            if (_upstream == null && upstreamUnitComponent != null) ResolveUnits();

            var sim = SimulationState.Instance;
            if (sim != null && !sim.isRunning) return;
            float simSpeed = sim != null ? Mathf.Clamp(sim.simSpeed, 0.25f, 4f) : 1f;

            float upRate = _upstream != null ? _upstream.OutputDeliveryRate : 1f;
            beltFillLevel = Mathf.MoveTowards(beltFillLevel, upRate > 0.05f ? 1f : 0f, Time.deltaTime * 0.28f * simSpeed);
            if (_downstream != null)
                _downstream.UpstreamFeedFactor = Mathf.Lerp(0.18f, 1.0f, beltFillLevel);

            float speed = beltSpeedMetersPerSec * simSpeed * Mathf.Lerp(0.15f, 1.0f, Mathf.Max(upRate, beltFillLevel));
            _phase = (_phase + (speed / _totalLen) * Time.deltaTime) % 1f;
            UpdateTrays();
        }

        private void UpdateTrays()
        {
            if (copTrays == null || !_ready) return;
            int n = copTrays.Length;
            for (int i = 0; i < n; i++)
            {
                var tr = copTrays[i];
                if (tr == null) continue;
                float u = (_phase + i / (float)n) % 1f;
                bool visible = u <= Mathf.Max(0.05f, beltFillLevel);
                tr.gameObject.SetActive(visible);
                if (!visible) continue;
                Vector3 p = EvaluatePathPoint(u, out Vector3 tan);
                tr.position = p;
                if (tan.sqrMagnitude > 0.0001f)
                    tr.rotation = Quaternion.LookRotation(tan, Vector3.up);
            }
        }

        public Vector3 EvaluatePathPoint(float u01, out Vector3 tangent)
        {
            tangent = Vector3.forward;
            if (!_ready) CachePath();
            if (!_ready || waypoints == null || waypoints.Length < 2) return transform.position;
            float d = Mathf.Clamp01(u01) * _totalLen;
            for (int i = 1; i < waypoints.Length; i++)
            {
                if (d <= _cumLen[i] || i == waypoints.Length - 1)
                {
                    float seg = Mathf.Max(0.001f, _cumLen[i] - _cumLen[i - 1]);
                    float t = Mathf.Clamp01((d - _cumLen[i - 1]) / seg);
                    tangent = (waypoints[i] - waypoints[i - 1]).normalized;
                    return Vector3.Lerp(waypoints[i - 1], waypoints[i], t);
                }
            }
            return waypoints[0];
        }
    }
}
