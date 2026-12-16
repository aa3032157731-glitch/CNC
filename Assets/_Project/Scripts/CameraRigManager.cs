using System;
using System.Collections.Generic;
using ECM.Components;
using ECM.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CNC.DigitalTwin
{
    /// <summary>协调鸟瞰、步行、工位聚焦与自动巡检。切换前保存漫游视角，交由单机或物料跟拍控制时暂停本机输入。</summary>
    public class CameraRigManager : MonoBehaviour
    {
        public static CameraRigManager Instance { get; private set; }

        [Header("Scene References")]
        public Camera mainCamera;
        public GameObject fpsPlayerRoot;
        public BaseFirstPersonController fpsController;
        public MouseLook fpsMouseLook;
        public Transform fpsCameraAnchor; // 第一人称相机原来的父节点

        [Header("Roof Cutaway Targets")]
        public List<GameObject> workshop1RoofObjects = new List<GameObject>();
        public List<GameObject> workshop2RoofObjects = new List<GameObject>();

        [Header("Orbit Settings")]
        public float orbitSensitivity = 2.6f;
        public float panSpeed = 0.08f;
        public float zoomSpeed = 24f;
        public float minDistance = 12f;
        public float maxDistance = 280f;
        public float smoothFactor = 7.5f;

        [Header("Auto Tour Settings")]
        public float tourDwellSeconds = 8.5f;

        public CameraViewMode CurrentViewMode { get; private set; } = CameraViewMode.FirstPersonWalk;
        public CameraViewMode LastFactoryViewMode { get; private set; } = CameraViewMode.FirstPersonWalk;
        public WorkshopHall CurrentHall { get; private set; } = WorkshopHall.SpinningHall;
        public bool IsRoofCutaway { get; private set; }
        public bool IsAutoTourPaused { get; private set; }
        public bool ExternalCameraControl { get; set; }

        public event Action<CameraViewMode> OnViewModeChanged;
        public event Action<WorkshopHall> OnHallChanged;
        public event Action<bool> OnRoofCutawayChanged;

        // 环绕与过渡参数
        private Vector3 _targetPivot = new Vector3(74f, 6f, 145f);
        private Vector3 _currentPivot = new Vector3(74f, 6f, 145f);
        private float _targetYaw = -42f;
        private float _currentYaw = -42f;
        private float _targetPitch = 36f;
        private float _currentPitch = 36f;
        private float _targetDistance = 175f;
        private float _currentDistance = 175f;

        private bool _isFlying;
        private Vector3 _flyStartPos, _flyEndPos;
        private Quaternion _flyStartRot, _flyEndRot;
        private float _flyProgress;
        private float _flyDuration = 1.15f;

        private float _tourTimer;
        private int _tourStationIndex;
        private bool _isRightOrbitDragging;
        private bool _isLeftOrbitDragging;
        private bool _isMiddlePanDragging;

        [Header("First-Person Grounded Spawns & Eye Height")]
        public Vector3 fpsCameraLocalOffset = new Vector3(0f, 4.8f, 0f);
        public float hall1FloorY = 1.10f;
        public float hall2FloorY = 3.80f;

        private readonly Vector3 _fpsHall1Spawn = new Vector3(198f, 1.18f, 162f);
        private readonly Vector3 _fpsHall2Spawn = new Vector3(39.5f, 3.88f, 358f);
        private CharacterMovement _fpsMovement;
        private Rigidbody _fpsRigidbody;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (fpsPlayerRoot == null) fpsPlayerRoot = GameObject.Find("ECM_FirstPerson");
            if (fpsPlayerRoot != null)
            {
                if (fpsController == null) fpsController = fpsPlayerRoot.GetComponent<BaseFirstPersonController>();
                if (fpsMouseLook == null) fpsMouseLook = fpsPlayerRoot.GetComponent<MouseLook>();
                _fpsMovement = fpsPlayerRoot.GetComponent<CharacterMovement>();
                _fpsRigidbody = fpsPlayerRoot.GetComponent<Rigidbody>();
                if (fpsCameraAnchor == null && mainCamera != null && mainCamera.transform.IsChildOf(fpsPlayerRoot.transform))
                    fpsCameraAnchor = mainCamera.transform.parent;

                // 相机仍在角色层级中时读取已标定的眼高
                if (mainCamera != null && fpsCameraAnchor != null && mainCamera.transform.parent == fpsCameraAnchor)
                {
                    if (mainCamera.transform.localPosition.y >= 1.5f)
                        fpsCameraLocalOffset = mainCamera.transform.localPosition;
                }

                // 长车间需要较快的步行速度
                if (fpsController != null)
                {
                    fpsController.forwardSpeed = Mathf.Max(fpsController.forwardSpeed, 12f);
                    fpsController.backwardSpeed = Mathf.Max(fpsController.backwardSpeed, 9f);
                    fpsController.strafeSpeed = Mathf.Max(fpsController.strafeSpeed, 10f);
                    fpsController.runSpeedMultiplier = Mathf.Max(fpsController.runSpeedMultiplier, 2.4f);
                }
            }

            ApplySensitivity(AppLaunchContext.MouseSensitivity);

            // 按启动参数选择初始视角
            if (AppLaunchContext.InitialMode == AppMode.TeachingTour)
            {
                SetViewMode(CameraViewMode.StationFocus);
                FocusStation(0, true);
            }
            else
            {
                SetViewMode(AppLaunchContext.InitialCameraMode);
                if (CurrentViewMode == CameraViewMode.BirdEyeOrbit)
                {
                    SetRoofCutaway(true);
                    FocusHall(WorkshopHall.SpinningHall, true);
                }
            }
        }

        private void Update()
        {
            if (ExternalCameraControl)
                return;

            HandleGlobalHotkeys();

            if (CurrentViewMode == CameraViewMode.FirstPersonWalk)
            {
                if (Input.GetKeyDown(KeyCode.R))
                    ResetFpsPosition();

                CheckWalkSurface(0.55f);
                return;
            }

            if (CurrentViewMode == CameraViewMode.AutoTour)
            {
                UpdateAutoTour();
            }

            if (_isFlying)
            {
                UpdateFlight();
            }
            else
            {
                UpdateOrbitControl();
            }
        }

        private void HandleGlobalHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.F1)) SetViewMode(CameraViewMode.BirdEyeOrbit);
            else if (Input.GetKeyDown(KeyCode.F2)) SetViewMode(CameraViewMode.FirstPersonWalk);
            else if (Input.GetKeyDown(KeyCode.F3)) SetViewMode(CameraViewMode.AutoTour);
            else if (Input.GetKeyDown(KeyCode.F4)) ToggleRoofCutaway();
        }

        public void SetViewMode(CameraViewMode mode)
        {
            var state = SimulationState.Instance;
            int start = state != null ? state.selectedStationIndex : -1;
            if (state != null)
            {
                if (state.Interaction.Mode == InteractionMode.Journey)
                    CNC.FactoryUpgrade.BatchJourneyController.Instance?.StopJourney(false);
                if (mode == CameraViewMode.AutoTour && start >= 0)
                    state.SelectStation(-1);
                if (mode != CameraViewMode.StationFocus)
                    state.Interaction.Set(mode == CameraViewMode.AutoTour ? InteractionMode.Tour : InteractionMode.Factory);
            }
            ExternalCameraControl = false;
            CurrentViewMode = mode;
            if (mode == CameraViewMode.FirstPersonWalk || mode == CameraViewMode.BirdEyeOrbit)
                LastFactoryViewMode = mode;
            _isFlying = false;

            if (mode == CameraViewMode.FirstPersonWalk || mode == CameraViewMode.BirdEyeOrbit)
            {
                if (SimulationState.Instance != null && SimulationState.Instance.selectedStationIndex >= 0)
                    SimulationState.Instance.SelectStation(-1);
            }

            if (mode == CameraViewMode.FirstPersonWalk)
            {
                // 恢复室内屋顶并解除角色运动约束
                SetRoofCutaway(false);
                CheckWalkSurface(0.25f);
                if (_fpsRigidbody != null)
                {
                    _fpsRigidbody.isKinematic = false;
                    _fpsRigidbody.velocity = Vector3.zero;
                    _fpsRigidbody.angularVelocity = Vector3.zero;
                }
                if (_fpsMovement != null) _fpsMovement.enabled = true;
                AttachCameraToFps();
                if (fpsController != null) fpsController.enabled = true;
                // 默认释放光标，右键拖动时转向
                if (fpsMouseLook != null) fpsMouseLook.SetCursorLock(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                DetachCameraFromFps();
                if (fpsController != null) fpsController.enabled = false;
                if (_fpsMovement != null) _fpsMovement.enabled = false;
                if (_fpsRigidbody != null)
                {
                    _fpsRigidbody.velocity = Vector3.zero;
                    _fpsRigidbody.isKinematic = true;
                }
                if (fpsMouseLook != null) fpsMouseLook.SetCursorLock(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                if (mode == CameraViewMode.BirdEyeOrbit)
                {
                    SetRoofCutaway(true);
                    FocusHall(CurrentHall, false);
                }
                else if (mode == CameraViewMode.AutoTour)
                {
                    IsAutoTourPaused = false;
                    _tourTimer = 0f;
                    _tourStationIndex = Mathf.Max(0, start);
                    AimAtStation(_tourStationIndex, false, false);
                }
            }

            OnViewModeChanged?.Invoke(CurrentViewMode);
        }

        public void FocusHall(WorkshopHall hall, bool instant)
        {
            CurrentHall = hall;
            OnHallChanged?.Invoke(hall);

            if (CurrentViewMode == CameraViewMode.FirstPersonWalk)
            {
                TeleportFpsToHall(hall);
                return;
            }

            if (hall == WorkshopHall.SpinningHall)
            {
                _targetPivot = new Vector3(74f, 6f, 145f);
                _targetYaw = 46f;
                _targetPitch = 28f;
                _targetDistance = 168f;
            }
            else
            {
                _targetPivot = new Vector3(39.5f, 8.5f, 412f);
                _targetYaw = 180f;
                _targetPitch = 22f;
                _targetDistance = 64f;
            }

            if (instant)
            {
                _isFlying = false;
                _currentPivot = _targetPivot;
                _currentYaw = _targetYaw;
                _currentPitch = _targetPitch;
                _currentDistance = _targetDistance;
                ApplyOrbitTransform();
            }
            else
            {
                Vector3 endPos = ComputeOrbitPosition(_targetPivot, _targetYaw, _targetPitch, _targetDistance);
                Quaternion endRot = Quaternion.LookRotation((_targetPivot - endPos).normalized, Vector3.up);
                StartFlight(endPos, endRot, 1.0f);
            }
        }

        /// <summary>手动点选与教学入口会请求实训，即使用户正在自动巡检。</summary>
        public void FocusStation(int stationIndex, bool instant = false) =>
            AimAtStation(stationIndex, instant, true);

        // 自动巡检只改变镜头与观察位置，不发出工位选中事件。
        private void AimAtStation(int stationIndex, bool instant, bool train)
        {
            var sim = SimulationState.Instance;
            if (sim == null || stationIndex < 0 || stationIndex >= sim.Stations.Count) return;

            var st = sim.Stations[stationIndex];
            CurrentHall = st.hall;
            OnHallChanged?.Invoke(CurrentHall);

            // 记录最后一次漫游或鸟瞰视角，方便退出时恢复
            if (CurrentViewMode == CameraViewMode.FirstPersonWalk || CurrentViewMode == CameraViewMode.BirdEyeOrbit)
                LastFactoryViewMode = CurrentViewMode;

            if (CurrentViewMode == CameraViewMode.FirstPersonWalk)
            {
                DetachCameraFromFps();
                if (fpsController != null) fpsController.enabled = false;
                if (_fpsMovement != null) _fpsMovement.enabled = false;
                if (_fpsRigidbody != null)
                {
                    _fpsRigidbody.velocity = Vector3.zero;
                    _fpsRigidbody.isKinematic = true;
                }
                if (fpsMouseLook != null) fpsMouseLook.SetCursorLock(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (train)
            {
                CurrentViewMode = CameraViewMode.StationFocus;
                OnViewModeChanged?.Invoke(CurrentViewMode);
            }

            // 室内观察保留天花与照明
            SetRoofCutaway(false);

            if (train)
            {
                sim.SelectStation(stationIndex);
                // 详细设备的局部镜头已同步接管，不能再用车间的世界坐标覆盖它。
                if (ExternalCameraControl) return;
            }
            else sim.Interaction.Set(InteractionMode.Tour, stationIndex);

            Vector3 camPos = st.focusCameraPos;
            Vector3 lookAt = st.focusLookAtPos;
            Vector3 offset = camPos - lookAt;
            float dist = Mathf.Max(offset.magnitude, 10f);
            Vector3 dir = offset / dist;

            _targetPivot = lookAt;
            _targetDistance = dist;
            _targetPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(dir.y, -0.95f, 0.95f)) * Mathf.Rad2Deg, 5f, 75f);
            _targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

            if (instant)
            {
                _isFlying = false;
                _currentPivot = _targetPivot;
                _currentYaw = _targetYaw;
                _currentPitch = _targetPitch;
                _currentDistance = _targetDistance;
                ApplyOrbitTransform();
            }
            else
            {
                Quaternion endRot = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
                StartFlight(camPos, endRot, 1.15f);
            }
        }

        /// <summary>释放外部镜头控制并恢复进入观察前的车间视角。</summary>
        public void ExitStationFocusToFactory()
        {
            ExternalCameraControl = false;
            if (SimulationState.Instance != null)
            {
                if (SimulationState.Instance.currentMode == AppMode.TeachingTour)
                    SimulationState.Instance.SetMode(AppMode.Dashboard);
                SimulationState.Instance.SelectStation(-1);
            }
            SetViewMode(LastFactoryViewMode == CameraViewMode.BirdEyeOrbit
                ? CameraViewMode.BirdEyeOrbit
                : CameraViewMode.FirstPersonWalk);
        }

        public void NextTourStation()
        {
            if (CurrentViewMode != CameraViewMode.AutoTour || ExternalCameraControl) return;
            var sim = SimulationState.Instance;
            if (sim == null) return;
            _tourStationIndex = (_tourStationIndex + 1) % sim.Stations.Count;
            _tourTimer = 0f;
            AimAtStation(_tourStationIndex, false, false);
        }

        public void PrevTourStation()
        {
            if (CurrentViewMode != CameraViewMode.AutoTour || ExternalCameraControl) return;
            var sim = SimulationState.Instance;
            if (sim == null) return;
            _tourStationIndex = (_tourStationIndex - 1 + sim.Stations.Count) % sim.Stations.Count;
            _tourTimer = 0f;
            AimAtStation(_tourStationIndex, false, false);
        }

        public void ToggleAutoTourPause()
        {
            IsAutoTourPaused = !IsAutoTourPaused;
        }

        public void ToggleRoofCutaway()
        {
            SetRoofCutaway(!IsRoofCutaway);
        }

        public void SetRoofCutaway(bool cutaway)
        {
            IsRoofCutaway = cutaway;
            bool visible = !cutaway;
            for (int i = 0; i < workshop1RoofObjects.Count; i++)
                if (workshop1RoofObjects[i] != null) workshop1RoofObjects[i].SetActive(visible);
            for (int i = 0; i < workshop2RoofObjects.Count; i++)
                if (workshop2RoofObjects[i] != null) workshop2RoofObjects[i].SetActive(visible);

            if (SimulationState.Instance != null)
                SimulationState.Instance.roofCutawayEnabled = cutaway;
            OnRoofCutawayChanged?.Invoke(cutaway);
        }

        public void ApplySensitivity(float sens)
        {
            AppLaunchContext.MouseSensitivity = sens;
            orbitSensitivity = sens * 1.3f;
            if (fpsMouseLook != null)
            {
                fpsMouseLook.lateralSensitivity = sens;
                fpsMouseLook.verticalSensitivity = sens;
            }
        }

        private void CheckWalkSurface(float tolerance)
        {
            if (fpsPlayerRoot == null) return;
            var p = fpsPlayerRoot.transform.position;
            // 工位观察可能跨车间，返回时应按角色位置判断所在车间
            var hall = p.z >= TransferPassage.EndZ ? WorkshopHall.InspectionWarehouse :
                p.z <= TransferPassage.StartZ ? WorkshopHall.SpinningHall : CurrentHall;
            if (hall != CurrentHall)
            {
                CurrentHall = hall;
                OnHallChanged?.Invoke(hall);
            }
            float floor = TransferPassage.OnBridge(p) ? TransferPassage.Height(p.z) :
                (hall == WorkshopHall.SpinningHall ? hall1FloorY : hall2FloorY);
            if (p.y < floor - tolerance) TeleportFpsToHall(hall);
        }

        public void ResetFpsPosition()
        {
            TeleportFpsToHall(CurrentHall);
        }

        private void TeleportFpsToHall(WorkshopHall hall)
        {
            if (fpsPlayerRoot == null) return;
            Vector3 target = hall == WorkshopHall.SpinningHall ? _fpsHall1Spawn : _fpsHall2Spawn;
            Quaternion targetRot = hall == WorkshopHall.SpinningHall
                ? Quaternion.Euler(0f, -122f, 0f)
                : Quaternion.Euler(0f, 0f, 0f);

            fpsPlayerRoot.transform.position = target;
            fpsPlayerRoot.transform.rotation = targetRot;
            if (_fpsRigidbody == null) _fpsRigidbody = fpsPlayerRoot.GetComponent<Rigidbody>();
            if (_fpsRigidbody != null)
            {
                _fpsRigidbody.position = target;
                _fpsRigidbody.rotation = targetRot;
                if (!_fpsRigidbody.isKinematic)
                {
                    _fpsRigidbody.velocity = Vector3.zero;
                    _fpsRigidbody.angularVelocity = Vector3.zero;
                }
            }
            Physics.SyncTransforms();

            if (mainCamera != null && fpsCameraAnchor != null && mainCamera.transform.parent == fpsCameraAnchor)
            {
                mainCamera.transform.localPosition = fpsCameraLocalOffset;
                mainCamera.transform.localRotation = Quaternion.identity;
            }
            if (fpsMouseLook != null && mainCamera != null)
                fpsMouseLook.Init(fpsPlayerRoot.transform, mainCamera.transform);
        }

        private void AttachCameraToFps()
        {
            if (mainCamera == null || fpsCameraAnchor == null) return;
            mainCamera.transform.SetParent(fpsCameraAnchor, false);
            // 保留场景按模型比例校准的眼高，避免镜头贴地
            mainCamera.transform.localPosition = fpsCameraLocalOffset;
            mainCamera.transform.localRotation = Quaternion.identity;
            if (fpsMouseLook != null && fpsPlayerRoot != null)
                fpsMouseLook.Init(fpsPlayerRoot.transform, mainCamera.transform);
        }

        private void DetachCameraFromFps()
        {
            if (mainCamera == null) return;
            if (mainCamera.transform.parent != null)
                mainCamera.transform.SetParent(null, true);
        }

        private void StartFlight(Vector3 endPos, Quaternion endRot, float duration)
        {
            if (mainCamera == null) return;
            _flyStartPos = mainCamera.transform.position;
            _flyStartRot = mainCamera.transform.rotation;
            _flyEndPos = endPos;
            _flyEndRot = endRot;
            _flyDuration = Mathf.Max(0.25f, duration);
            _flyProgress = 0f;
            _isFlying = true;
        }

        private void UpdateFlight()
        {
            _flyProgress += Time.unscaledDeltaTime / _flyDuration;
            float t = Mathf.Clamp01(_flyProgress);
            // 三次插值使过渡两端速度平缓
            float eased = t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;

            mainCamera.transform.position = Vector3.Lerp(_flyStartPos, _flyEndPos, eased);
            mainCamera.transform.rotation = Quaternion.Slerp(_flyStartRot, _flyEndRot, eased);

            if (t >= 1f)
            {
                _isFlying = false;
                _currentPivot = _targetPivot;
                _currentYaw = _targetYaw;
                _currentPitch = _targetPitch;
                _currentDistance = _targetDistance;
            }
        }

        private void UpdateAutoTour()
        {
            if (IsAutoTourPaused || _isFlying) return;
            _targetYaw += 6.5f * Time.unscaledDeltaTime; // 停留时缓慢环绕设备
            _tourTimer += Time.unscaledDeltaTime;
            if (_tourTimer >= tourDwellSeconds)
            {
                NextTourStation();
            }
        }

        private void UpdateOrbitControl()
        {
            if (mainCamera == null) return;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (Input.GetMouseButtonDown(1) && !overUI) _isRightOrbitDragging = true;
            if (!Input.GetMouseButton(1)) _isRightOrbitDragging = false;
            if (CurrentViewMode == CameraViewMode.StationFocus && Input.GetMouseButtonDown(0) && !overUI) _isLeftOrbitDragging = true;
            if (!Input.GetMouseButton(0) || CurrentViewMode != CameraViewMode.StationFocus) _isLeftOrbitDragging = false;
            if (Input.GetMouseButtonDown(2) && !overUI) _isMiddlePanDragging = true;
            if (!Input.GetMouseButton(2)) _isMiddlePanDragging = false;

            // 右键拖动环绕，聚焦时也支持左键
            if (_isRightOrbitDragging || _isLeftOrbitDragging)
            {
                _targetYaw += Input.GetAxis("Mouse X") * orbitSensitivity * 1.4f;
                _targetPitch -= Input.GetAxis("Mouse Y") * orbitSensitivity * 1.2f;
                _targetPitch = Mathf.Clamp(_targetPitch, 8f, 82f);
            }

            // 中键平移
            if (_isMiddlePanDragging)
            {
                float scale = _targetDistance * panSpeed * 0.025f;
                Vector3 right = mainCamera.transform.right;
                Vector3 forward = Vector3.ProjectOnPlane(mainCamera.transform.forward, Vector3.up).normalized;
                _targetPivot -= (right * Input.GetAxis("Mouse X") + forward * Input.GetAxis("Mouse Y")) * scale * 12f;
            }

            if (!overUI)
            {
                // 滚轮缩放
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - scroll * zoomSpeed * (_targetDistance * 0.03f + 1.5f), minDistance, maxDistance);
                }
            }

            // 鸟瞰和聚焦时使用方向键位及升降键自由移动
            if (CurrentViewMode == CameraViewMode.BirdEyeOrbit || CurrentViewMode == CameraViewMode.StationFocus)
            {
                float h = Input.GetAxis("Horizontal");
                float v = Input.GetAxis("Vertical");
                float upDown = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
                if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f || Mathf.Abs(upDown) > 0.01f)
                {
                    Vector3 right = mainCamera.transform.right;
                    Vector3 forward = Vector3.ProjectOnPlane(mainCamera.transform.forward, Vector3.up).normalized;
                    float shiftMult = Input.GetKey(KeyCode.LeftShift) ? 2.2f : 1.0f;
                    float moveSpd = Mathf.Clamp(_targetDistance * 0.45f, 16f, 88f) * shiftMult;
                    _targetPivot += (right * h + forward * v + Vector3.up * (upDown * 0.6f)) * (moveSpd * Time.unscaledDeltaTime);
                    float minPivotY = (CurrentHall == WorkshopHall.SpinningHall ? hall1FloorY : hall2FloorY) + 1.0f;
                    _targetPivot.y = Mathf.Clamp(_targetPivot.y, minPivotY, 55f);
                }
            }

            float k = 1f - Mathf.Exp(-smoothFactor * Time.unscaledDeltaTime);
            _currentPivot = Vector3.Lerp(_currentPivot, _targetPivot, k);
            _currentYaw = Mathf.LerpAngle(_currentYaw, _targetYaw, k);
            _currentPitch = Mathf.Lerp(_currentPitch, _targetPitch, k);
            _currentDistance = Mathf.Lerp(_currentDistance, _targetDistance, k);
            ApplyOrbitTransform();
        }

        private void ApplyOrbitTransform()
        {
            if (mainCamera == null) return;
            Vector3 pos = ComputeOrbitPosition(_currentPivot, _currentYaw, _currentPitch, _currentDistance);
            float minCamY = (CurrentHall == WorkshopHall.SpinningHall ? hall1FloorY : hall2FloorY) + 1.8f;
            if (pos.y < minCamY) pos.y = minCamY; // 限制最低高度，防止穿透两车间地面
            mainCamera.transform.position = pos;
            mainCamera.transform.LookAt(_currentPivot, Vector3.up);
        }

        private static Vector3 ComputeOrbitPosition(Vector3 pivot, float yawDeg, float pitchDeg, float dist)
        {
            // 球面坐标中仰角为正表示相机位置升高。
            float yawRad = yawDeg * Mathf.Deg2Rad;
            float pitchRad = pitchDeg * Mathf.Deg2Rad;
            float cosP = Mathf.Cos(pitchRad);
            Vector3 offset = new Vector3(
                Mathf.Sin(yawRad) * cosP,
                Mathf.Sin(pitchRad),
                Mathf.Cos(yawRad) * cosP
            ) * dist;
            return pivot + offset;
        }
    }
}
