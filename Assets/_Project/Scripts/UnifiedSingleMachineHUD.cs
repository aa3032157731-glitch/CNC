using System.Collections.Generic;
using CNC.FactoryUpgrade;
using CNC.TrainAR;
using TMPro;
using UnityEngine;

namespace CNC.DigitalTwin
{
    /// <summary>主场景单机实训入口。负责设备注册、进入与退出，并保留旧场景和编辑器调用的公开操作。</summary>
    public class UnifiedSingleMachineHUD : MonoBehaviour
    {
        public static UnifiedSingleMachineHUD Instance { get; private set; }

        [Header("Core Scene References")]
        public Camera targetCamera;
        public CameraRigManager cameraRig;
        public DigitalTwinHUD factoryHud;
        public MachineRaycaster machineRaycaster;

        [Header("Upgraded High-Detail Procedural Machines (IFactoryMachineUnit)")]
        public List<MonoBehaviour> upgradedMachineUnits = new List<MonoBehaviour>();

        [Header("Legacy ST-03 Direct Fallback Refs")]
        public Transform heroCardingRoot;
        public TrainAR_CardingAnimator cardingAnimator;
        public TrainAR_MaterialFlowAnimator materialFlowAnimator;
        public TrainAR_StyleSwitcher styleSwitcher;

        [Header("Crisp SDF Fonts (72pt Noto Sans SC)")]
        public TMP_FontAsset uiFont;
        public TMP_FontAsset uiFontBold;

        [Header("Industrial controls")]
        public Sprite spCardGlass;
        public Sprite spSubcard;
        public Sprite spPillGlass;
        public Sprite spPillActiveSky;
        public Sprite spPillActiveWhite;
        public Sprite spPillIdle;
        public Sprite spPillGreen;
        public Sprite spPillDanger;
        public Sprite spBarPill;

        public bool IsActive { get; private set; }
        public int ActiveStationIndex { get; private set; } = -1;
        public IFactoryMachineUnit ActiveUnit { get; private set; }
        internal bool HasDetailedUnit => ActiveUnit != null && ActiveUnit.MachineRoot != null && ActiveUnit.Profile != null;

        private readonly Dictionary<int, IFactoryMachineUnit> _unitMap = new Dictionary<int, IFactoryMachineUnit>();

        private TrainingView _view;
        private TrainingView View => _view ?? (_view = new TrainingView(this));
        private TrainingSessionController _session;
        private TrainingPresenter _presenter;
        private MachineInspectionController _inspection;
        public TrainingProgress Progress => IsActive ? _session?.Current : null;

        private void Awake()
        {
            Instance = this;
            RebuildUnitRegistry();
        }

        public void RebuildUnitRegistry()
        {
            _unitMap.Clear();
            if (upgradedMachineUnits != null)
            {
                for (int i = 0; i < upgradedMachineUnits.Count; i++)
                {
                    if (upgradedMachineUnits[i] is IFactoryMachineUnit u && !_unitMap.ContainsKey(u.StationIndex))
                        _unitMap[u.StationIndex] = u;
                }
            }
            // 先采用场景明确指定的主机，再按工位补全未注册设备
            foreach (var mb in FindObjectsOfType<MonoBehaviour>(true))
            {
                if (mb is IFactoryMachineUnit u && u.MachineRoot != null)
                {
                    if (!_unitMap.ContainsKey(u.StationIndex))
                        _unitMap[u.StationIndex] = u;
                }
            }
        }


        private void Start()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (cameraRig == null) cameraRig = CameraRigManager.Instance;
            if (factoryHud == null) factoryHud = DigitalTwinHUD.Instance;
            if (machineRaycaster == null) machineRaycaster = MachineRaycaster.Instance;
            RebuildUnitRegistry();
            BuildHudNow();
            if (!IsActive) View.SetVisible(false);

            var sim = SimulationState.Instance;
            if (sim == null) return;
            sim.OnStationSelected += HandleStationSelected;
            sim.OnTelemetryTick += View.HandleTelemetryTick;
            sim.OnSimulationChanged += View.HandleSimulationChanged;
            if (sim.selectedStationIndex >= 0 && !IsActive)
                EnterStation(sim.selectedStationIndex, true);
        }

        private void OnDestroy()
        {
            var sim = SimulationState.Instance;
            if (sim != null && _view != null)
            {
                sim.OnStationSelected -= HandleStationSelected;
                sim.OnTelemetryTick -= _view.HandleTelemetryTick;
                sim.OnSimulationChanged -= _view.HandleSimulationChanged;
            }
            if (IsActive) WorldStationMarker.GlobalSuppress = false;
            _view?.Dispose();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsActive) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (!View.CloseTopPanel()) ExitToFactory();
                return;
            }
            if (View.RetryOpen) return;
            if (HasDetailedUnit)
            {
                HandleUnitShortcuts();
                _inspection.Tick();
                View.Tick();
            }
            else if (Input.GetKeyDown(KeyCode.R)) ResetCurrentView();
        }

        private void HandleStationSelected(int idx)
        {
            if (idx < 0) { if (IsActive) DeactivateOverlayOnly(); }
            else if (!IsActive || idx != ActiveStationIndex) EnterStation(idx);
        }

        /// <summary>绑定当前工位、课程和镜头。编辑器直接截图时也允许在没有全厂实例的情况下调用。</summary>
        public void EnterStation(int stationIndex, bool instant = false)
        {
            var sim = SimulationState.Instance;
            if (stationIndex < 0 || stationIndex >= (sim != null ? sim.Stations.Count : 9)) return;
            if (BatchJourneyController.Instance != null && BatchJourneyController.Instance.IsActive)
                BatchJourneyController.Instance.StopJourney(false);
            if (_unitMap.Count == 0) RebuildUnitRegistry();
            if (IsActive && ActiveUnit != null && ActiveStationIndex != stationIndex)
                CleanupUnitOnExit(ActiveUnit);
            BuildHudNow();
            ActiveStationIndex = stationIndex;
            _unitMap.TryGetValue(stationIndex, out var unit);
            ActiveUnit = unit;
            IsActive = true;

            _session = sim != null ? sim.Training : _session ?? new TrainingSessionController();
            _session.Enter(stationIndex, HasDetailedUnit ? unit.Profile : null);
            InteractionModeController.Activate(InteractionMode.Training, stationIndex,
                cameraRig, machineRaycaster, factoryHud, HasDetailedUnit);
            if (sim != null && sim.selectedStationIndex != stationIndex) sim.SelectStation(stationIndex);
            View.SetVisible(true);
            _presenter = null;
            _inspection = null;
            if (HasDetailedUnit)
            {
                unit.ApplyDistanceLod(0);
                unit.SetViewMode(TrainARViewMode.Cutaway);
                _inspection = new MachineInspectionController(targetCamera, unit, part => _presenter.Pick(part));
                _presenter = new TrainingPresenter(_session, View, _inspection, unit);
                _presenter.Switch(Progress.Module, instant);
            }
            else View.RefreshControls();
        }

        public void ExitToFactory()
        {
            if (!IsActive) return;
            DeactivateOverlayOnly();
            if (cameraRig != null) cameraRig.ExitStationFocusToFactory();
            else SimulationState.Instance?.SelectStation(-1);
        }

        private void DeactivateOverlayOnly()
        {
            if (ActiveUnit != null) CleanupUnitOnExit(ActiveUnit);
            _session?.Leave();
            _inspection = null;
            _presenter = null;
            IsActive = false;
            ActiveStationIndex = -1;
            ActiveUnit = null;
            View.SetVisible(false);
            InteractionModeController.Activate(InteractionMode.Factory, -1, cameraRig, machineRaycaster, factoryHud);
        }

        private static void CleanupUnitOnExit(IFactoryMachineUnit unit)
        {
            // 各机型清除故障时可能改写转速。最后再应用全厂最新指令，避免停机设备短暂重启。
            unit.ClearAllFaultVisuals();
            unit.SetFocusedParts(null);
            unit.SetViewMode(TrainARViewMode.Cutaway);
            FullLineMaterialFlowManager.ApplyFactoryState(unit, SimulationState.Instance);
        }

        /// <summary>弹出确认框，不立即销毁学习进度。</summary>
        public void RequestRetry()
        {
            if (HasDetailedUnit && Progress?.Module == TrainingModule.Assessment)
                View.SetRetry(true);
        }

        public void CancelRetry() => View.SetRetry(false);

        public void ConfirmRetry()
        {
            if (!IsActive || !View.RetryOpen) return;
            View.SetRetry(false);
            _session.ResetCurrent();
            ExitToFactory();
        }

        public void JumpToStation(int stationIndex)
        {
            SetToolsOpen(false);
            if (cameraRig != null) cameraRig.FocusStation(stationIndex, false);
            else if (SimulationState.Instance != null) SimulationState.Instance.SelectStation(stationIndex);
            else EnterStation(stationIndex, false);
        }

        private void HandleUnitShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectUnitViewMode(TrainARViewMode.Cutaway);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectUnitViewMode(TrainARViewMode.Solid);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectUnitViewMode(TrainARViewMode.Exploded);
            if (Input.GetKeyDown(KeyCode.Space)) ToggleUnitPlay();
            if (Input.GetKeyDown(KeyCode.O)) ToggleUnitStyle();
            if (Input.GetKeyDown(KeyCode.R)) ResetCurrentView();
        }


        public void ApplyUnitCameraImmediate() => _inspection?.ApplyUnitCameraImmediate();
        public void SetUnitOverviewImmediate() => _inspection?.SetUnitOverviewImmediate();
        // 兼容旧版梳棉机调用
        public void SetST03OverviewImmediate() => SetUnitOverviewImmediate();

        public void ResetCurrentView()
        {
            if (HasDetailedUnit)
            {
                var p = ActiveUnit.Profile;
                _inspection.SetUnitCameraTarget(p.overviewPivot, p.overviewYaw, p.overviewPitch, p.overviewDist, false);
                ActiveUnit.SetFocusedParts(null);
            }
            else if (cameraRig != null && ActiveStationIndex >= 0)
            {
                cameraRig.FocusStation(ActiveStationIndex, false);
            }
        }

        // 保留原序列化入口，供场景按钮和旧编辑器工具调用。
        public Canvas BuildHudNow(bool forceScreenSpaceCamera = false) => View.BuildHudNow(forceScreenSpaceCamera);
        public void SetDeviceInfoOpen(bool open) => View.SetDeviceInfoOpen(open);
        public void SetDetailsOpen(bool open) => View.SetDetailsOpen(open);
        public void SetToolsOpen(bool open) => View.SetToolsOpen(open);
        public void ToggleDeviceInfo() => View.ToggleDeviceInfo();
        public void ToggleDetails() => View.ToggleDetails();
        public void ToggleTools() => View.ToggleTools();
        public void SwitchGenericStage(int stageIdx) => View.SwitchGenericStage(stageIdx);
        public void SelectGenericKeyPoint(int ptIdx) => View.SelectGenericKeyPoint(ptIdx);
        public void SubmitGenericQuizChoice(int optIdx) => View.SubmitGenericQuizChoice(optIdx);
        public void SwitchUnitModule(TrainingModule module, bool instantCamera = false)
        {
            if (!View.RetryOpen) _presenter?.Switch(module, instantCamera);
        }
        public void SelectUnitStructureStage(int idx, bool instantCamera = false) => _presenter?.Visit(idx, instantCamera);
        public void StartUnitFault(int faultIdx, bool escalatedToRed, bool instantCamera = false) =>
            _presenter?.BeginFault(faultIdx, escalatedToRed, instantCamera);
        public void OnFaultStopOrRestart() => _presenter?.Act(FaultAction.StopOrRestart);
        public void OnFaultPrimaryAction() => _presenter?.Act(FaultAction.Primary);
        public void OnFaultSecondaryAction() => _presenter?.Act(FaultAction.Secondary);
        public void SelectUnitQuiz(int idx, bool instantCamera = false) => _presenter?.Question(idx, instantCamera);
        public void SubmitUnitQuizChoice(int optIdx) => _presenter?.Answer(optIdx);

        // 保留原梳棉机工具的调用方式
        public void SwitchST03Module(TrainingModule module, bool instantCamera = false) => SwitchUnitModule(module, instantCamera);
        public void StartST03Fault(FaultScenarioType scenario, bool escalatedToRed, bool instantCamera = false) => StartUnitFault((int)scenario, escalatedToRed, instantCamera);
        public void SelectST03Quiz(int idx, bool instantCamera = false) => SelectUnitQuiz(idx, instantCamera);
        public void SubmitST03QuizChoice(int optIdx) => SubmitUnitQuizChoice(optIdx);


        public void SelectUnitViewMode(TrainARViewMode mode)
        {
            if (!HasDetailedUnit) return;
            ActiveUnit.SetViewMode(mode);
            View.RefreshControls();
        }

        public void ToggleUnitPlay()
        {
            if (!HasDetailedUnit) return;
            ActiveUnit.IsRunning = !ActiveUnit.IsRunning;
            View.RefreshControls();
        }

        public void ToggleUnitStyle()
        {
            if (!HasDetailedUnit || !ActiveUnit.SupportsStyleSwitch) return;
            ActiveUnit.ToggleVisualStyle();
            View.RefreshControls();
        }
    }
}
