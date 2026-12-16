using System;
using CNC.FactoryUpgrade;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CNC.DigitalTwin
{
    /// <summary>以设备局部坐标计算观察位置。点击时只回传零件标识，具体教学动作由展示协调器解释。</summary>
    internal sealed class MachineInspectionController
    {
        // 相对于设备根节点的环绕参数
        private Vector3 _pivot, _targetPivot;
        private float _yaw, _targetYaw, _pitch, _targetPitch, _distance, _targetDistance;
        private Vector3 _mouseDownPos;
        private bool _dragged;
        private bool _pressedOnMachine;

        private readonly Camera targetCamera;
        private readonly IFactoryMachineUnit ActiveUnit;
        private readonly Action<string> _pick;

        internal MachineInspectionController(Camera camera, IFactoryMachineUnit unit, Action<string> pick)
        {
            targetCamera = camera;
            ActiveUnit = unit;
            _pick = pick;
        }

        internal void Tick()
        {
            HandleUnitOrbitAndPicking();
            SmoothUpdateUnitCamera();
        }

        // 用参考视场角换算局部距离，避免不同镜头下设备在画面中忽大忽小。
        private float GetFovDistanceFactor()
        {
            float fov = targetCamera != null ? targetCamera.fieldOfView : 55f;
            float refTan = Mathf.Tan(38f * 0.5f * Mathf.Deg2Rad);
            float curTan = Mathf.Tan(Mathf.Clamp(fov, 25f, 85f) * 0.5f * Mathf.Deg2Rad);
            return refTan / Mathf.Max(0.1f, curTan);
        }

        private void HandleUnitOrbitAndPicking()
        {
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Input.GetMouseButtonDown(0))
            {
                _pressedOnMachine = !overUi;
                _mouseDownPos = Input.mousePosition;
                _dragged = false;
            }
            if (_pressedOnMachine && !overUi && Input.GetMouseButton(0))
            {
                float dx = Input.GetAxis("Mouse X");
                float dy = Input.GetAxis("Mouse Y");
                if (Vector3.Distance(Input.mousePosition, _mouseDownPos) > 5f) _dragged = true;
                _targetYaw += dx * 4.2f;
                _targetPitch = Mathf.Clamp(_targetPitch - dy * 3.2f, 4f, 64f);
            }
            if (Input.GetMouseButtonUp(0))
            {
                // 在界面上按下再移出，或从车间刚进入单机时，松开按键都不应触发部件动作。
                if (_pressedOnMachine && !overUi && !_dragged) TryPickUnitPartAtMouse();
                _pressedOnMachine = false;
            }

            if (!overUi && Input.GetMouseButton(1) && targetCamera != null && ActiveUnit?.MachineRoot != null)
            {
                Transform root = ActiveUnit.MachineRoot;
                float scale = Mathf.Max(0.1f, root.lossyScale.x);
                float panScale = _distance * 0.0028f;
                Vector3 worldDelta = -(targetCamera.transform.right * Input.GetAxis("Mouse X") +
                                       targetCamera.transform.up * Input.GetAxis("Mouse Y")) * (panScale * 18f * scale);
                _targetPivot += root.InverseTransformVector(worldDelta);
                _targetPivot.y = Mathf.Clamp(_targetPivot.y, 0.25f, 2.8f);
            }

            if (!overUi)
            {
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.0001f)
                    _targetDistance = Mathf.Clamp(_targetDistance - scroll * 3.6f, 2.1f, 13.0f);
            }
        }

        private void TryPickUnitPartAtMouse()
        {
            if (targetCamera == null || ActiveUnit?.MachineRoot == null) return;
            Ray ray = targetCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 140f)) return;

            string partId = ActiveUnit.ResolvePartIdFromCollider(hit.transform);
            if (string.IsNullOrEmpty(partId)) return;

            _pick(partId);
        }

        private void SmoothUpdateUnitCamera()
        {
            float k = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            _pivot = Vector3.Lerp(_pivot, _targetPivot, k);
            _yaw = Mathf.LerpAngle(_yaw, _targetYaw, k);
            _pitch = Mathf.Lerp(_pitch, _targetPitch, k);
            _distance = Mathf.Lerp(_distance, _targetDistance, k);
            ApplyUnitCameraImmediate();
        }

        public void ApplyUnitCameraImmediate()
        {
            if (targetCamera == null || ActiveUnit?.MachineRoot == null) return;
            Transform root = ActiveUnit.MachineRoot;
            float effLocalDist = _distance * GetFovDistanceFactor();
            Quaternion localRot = Quaternion.Euler(-_pitch, _yaw, 0f);
            Vector3 localCamPos = _pivot + localRot * new Vector3(0f, 0f, effLocalDist);

            Vector3 worldPivot = root.TransformPoint(_pivot);
            Vector3 worldCamPos = root.TransformPoint(localCamPos);
            if (worldCamPos.y < 2.2f) worldCamPos.y = 2.2f;

            targetCamera.transform.position = worldCamPos;
            targetCamera.transform.LookAt(worldPivot, Vector3.up);
        }

        /// <summary>按设备局部支点、水平角和俯仰角（度）设置目标。即时模式用于截图，日常操作平滑过渡。</summary>
        internal void SetUnitCameraTarget(Vector3 pivot, float yaw, float pitch, float dist, bool instant)
        {
            _targetPivot = pivot; _targetYaw = yaw; _targetPitch = pitch; _targetDistance = dist;
            // 刚绑定设备时没有旧轴心，先建立合法观察距离，后续切换才做平滑插值。
            if (instant || _distance <= 0f)
            {
                _pivot = pivot; _yaw = yaw; _pitch = pitch; _distance = dist;
                ApplyUnitCameraImmediate();
            }
        }

        public void SetUnitOverviewImmediate()
        {
            if (ActiveUnit?.MachineRoot == null) return;
            var p = ActiveUnit.Profile;
            SetUnitCameraTarget(p.overviewPivot, p.overviewYaw, p.overviewPitch, p.overviewDist, true);
        }
    }
}
