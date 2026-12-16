using System;
using System.Collections.Generic;
using System.Text;
using CNC.FactoryUpgrade;
using CNC.TrainAR;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIImage = UnityEngine.UI.Image;

namespace CNC.DigitalTwin
{
    /// <summary>构建并缓存单机面板控件。按钮把操作转发到场景入口，布局代码不参与计分。</summary>
    internal abstract class TrainingUIBuilder
    {
        protected readonly UnifiedSingleMachineHUD Owner;
        protected bool HasDetailedUnit => Owner.HasDetailedUnit;
        protected IFactoryMachineUnit ActiveUnit => Owner.ActiveUnit;
        protected int ActiveStationIndex => Owner.ActiveStationIndex;
        protected TrainingProgress CurrentProg => Owner.Progress;
        protected GameObject _retryDialog;

        protected TrainingUIBuilder(UnifiedSingleMachineHUD owner) => Owner = owner;

        protected abstract void OnTopStatusButtonClicked();
        protected abstract void OnGenericPointNext();
        protected abstract void OnUnitStructureNext();
        protected abstract void OnFaultAdvanceClicked();
        protected abstract void OnUnitQuizNext();

        // 按需展开工具与详情，避免遮挡设备
        protected bool _detailsOpen;
        protected bool _toolsOpen;
        protected bool _deviceInfoOpen;

        // 缺少详细设备时的通用面板状态
        protected int _genericStage = 0;
        protected int _genericKeyPointIdx = 0;
        protected readonly Dictionary<int, int> _genericQuizAnswers = new Dictionary<int, int>();

        // 界面画布及字体材质
        protected Canvas _hudCanvas;
        protected GameObject _hudRoot;
        protected bool _uiBuilt;
        protected Material _crispRegularMat;
        protected Material _crispBoldMat;
        protected readonly StringBuilder _sb = new StringBuilder(512);

        // 顶部操作区与浮层
        protected Button _deviceNameBtn;
        protected TextMeshProUGUI _deviceNameBtnText;
        protected readonly Button[] _stageButtons = new Button[3];
        protected readonly TextMeshProUGUI[] _stageTitles = new TextMeshProUGUI[3];
        protected TextMeshProUGUI _foldLabel;
        protected Button _topStatusBtn;
        protected UIImage _topStatusBg;
        protected TextMeshProUGUI _topStatusText;
        protected TextMeshProUGUI _toolsToggleBtnText;
        protected GameObject _toolsPopover;
        protected GameObject _unitToolsBody;
        protected GameObject _genericToolsBody;
        protected TextMeshProUGUI _unitToolsHeader;
        protected Button _unitPrevStationBtn, _unitNextStationBtn;
        protected TextMeshProUGUI _unitPrevStationTxt, _unitNextStationTxt;

        // 双栏设备百科
        protected GameObject _deviceInfoPopover;
        protected TextMeshProUGUI _encTitle;
        protected TextMeshProUGUI _encSec1Hdr, _encSec1Body;
        protected TextMeshProUGUI _encSec2Hdr, _encSec2Body;
        protected TextMeshProUGUI _encSec3Hdr, _encSec3Body;
        protected TextMeshProUGUI _encSec4Hdr, _encSec4Body;

        // 详细设备工具
        protected Button[] _viewModeButtons;
        protected Button _doffBtn, _styleBtn;
        protected TextMeshProUGUI _playBtnText, _doffBtnText, _styleBtnText;

        // 通用设备工具
        protected Button[] _stationJumpButtons;
        protected TextMeshProUGUI _autoTourBtnText;

        // 底部教学操作区
        protected RectTransform _bottomStackRt;
        protected GameObject _violationBannerGo;
        protected TextMeshProUGUI _violationBannerText;
        protected GameObject _detailsDrawerGo;
        protected GameObject[] _unitDetailRoots;
        protected GameObject[] _unitStripRoots;
        protected GameObject[] _genDetailRoots;
        protected GameObject[] _genStripRoots;

        // 详细设备的三阶段控件
        protected TextMeshProUGUI _s1StripTitle, _s1StripSubtitle, _s1DetailBtnText, _s1NextBtnText;
        protected Button _s1PrevBtn, _s1NextBtn;
        protected Button[] _s1StepChips;
        protected TextMeshProUGUI[] _s1StepChipTexts;
        protected TextMeshProUGUI _s1DetailFlow, _s1DetailSummary, _s1DetailSafety;

        protected TextMeshProUGUI _s2StripTitle, _s2StripPrompt, _s2DetailBtnText;
        protected Button _s2StopBtn, _s2ClearBtn, _s2RecoverBtn, _s2AdvanceBtn;
        protected TextMeshProUGUI _s2StopText, _s2ClearText, _s2RecoverText, _s2AdvanceText;
        protected Button[] _s2ScenarioBtns;
        protected TextMeshProUGUI[] _s2ScenarioTexts;
        protected Button _s2PrecursorBtn, _s2AlarmBtn;
        protected TextMeshProUGUI _s2Mon0, _s2Mon1, _s2Mon2, _s2DetailFeedback;
        protected TextMeshProUGUI[] _s2StepTexts;

        protected TextMeshProUGUI _s3StripQuestion, _s3DetailBtnText, _s3NextBtnText;
        protected Button[] _s3OptBtns;
        protected TextMeshProUGUI[] _s3OptTexts;
        protected TextMeshProUGUI _s3DetailExplain, _s3DetailScore;

        // 旧版工位的三阶段控件
        protected TextMeshProUGUI _g1StripTitle, _g1StripSubtitle, _g1DetailBtnText, _g1NextBtnText;
        protected Button _g1PrevBtn, _g1NextBtn;
        protected Button[] _g1PointChips;
        protected TextMeshProUGUI _g1DetailFlow, _g1DetailGoal, _g1DetailSummary;

        protected TextMeshProUGUI _g2StripTitle, _g2StripTelemetry, _g2DetailBtnText;
        protected Button _g2ToggleRunBtn;
        protected TextMeshProUGUI _g2ToggleRunText;
        protected TextMeshProUGUI _g2RpmVal, _g2TempVal, _g2LoadVal, _g2SpecsText;
        protected UIImage _g2RpmBar, _g2TempBar, _g2LoadBar;

        protected TextMeshProUGUI _g3StripQuestion, _g3DetailBtnText, _g3NextBtnText;
        protected Button[] _g3OptBtns;
        protected TextMeshProUGUI[] _g3OptTexts;
        protected TextMeshProUGUI _g3DetailExplain, _g3DetailProgress;

        // 工业界面配色
        protected static readonly Color ColWhite = IndustrialUITheme.Text;
        protected static readonly Color ColSub = IndustrialUITheme.Secondary;
        protected static readonly Color ColSky = IndustrialUITheme.Accent;
        protected static readonly Color ColMint = IndustrialUITheme.Normal;
        protected static readonly Color ColAmber = IndustrialUITheme.Warning;
        protected static readonly Color ColDanger = IndustrialUITheme.Fault;
        protected static readonly Color ColGlassBg = IndustrialUITheme.Surface;
        protected static readonly Color ColSubcardBg = IndustrialUITheme.Raised;
        protected static readonly Color ColIdleBtn = IndustrialUITheme.Raised;
        protected static readonly Color ColTrack = IndustrialUITheme.Rule;
        // 字体材质与动态界面构建
        private void EnsureCrispFontMaterials()
        {
            if (_crispRegularMat == null && Owner.uiFont != null && Owner.uiFont.material != null)
            {
                _crispRegularMat = new Material(Owner.uiFont.material);
                if (_crispRegularMat.HasProperty("_FaceDilate")) _crispRegularMat.SetFloat("_FaceDilate", -0.02f);
                if (_crispRegularMat.HasProperty("_Sharpness")) _crispRegularMat.SetFloat("_Sharpness", 0.42f);
                if (_crispRegularMat.HasProperty("_OutlineWidth")) _crispRegularMat.SetFloat("_OutlineWidth", 0f);
            }
            if (_crispBoldMat == null && Owner.uiFontBold != null && Owner.uiFontBold.material != null)
            {
                _crispBoldMat = new Material(Owner.uiFontBold.material);
                if (_crispBoldMat.HasProperty("_FaceDilate")) _crispBoldMat.SetFloat("_FaceDilate", -0.03f);
                if (_crispBoldMat.HasProperty("_Sharpness")) _crispBoldMat.SetFloat("_Sharpness", 0.45f);
                if (_crispBoldMat.HasProperty("_OutlineWidth")) _crispBoldMat.SetFloat("_OutlineWidth", 0f);
            }
        }

        public Canvas BuildHudNow(bool forceScreenSpaceCamera = false)
        {
            if (_uiBuilt && _hudCanvas != null)
            {
                if (forceScreenSpaceCamera && Owner.targetCamera != null)
                {
                    _hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    _hudCanvas.worldCamera = Owner.targetCamera;
                    _hudCanvas.planeDistance = 0.5f;
                }
                return _hudCanvas;
            }
            _uiBuilt = true;
            EnsureCrispFontMaterials();

            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvasGo = new GameObject("Unified_SingleMachine_CinemaHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _hudRoot = canvasGo;
            _hudCanvas = canvasGo.GetComponent<Canvas>();
            if (forceScreenSpaceCamera && Owner.targetCamera != null)
            {
                _hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                _hudCanvas.worldCamera = Owner.targetCamera;
                _hudCanvas.planeDistance = 0.5f;
            }
            else _hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _hudCanvas.pixelPerfect = true;
            _hudCanvas.sortingOrder = 25;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // 左上工具栏
            var topLeftDock = CreateGlassPanel(canvasGo.transform, "TopLeftGlassDock", Owner.spCardGlass, ColGlassBg,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24, -18), new Vector2(564, 64));
            var tlHL = topLeftDock.AddComponent<HorizontalLayoutGroup>();
            tlHL.padding = new RectOffset(10, 10, 8, 8); tlHL.spacing = 10;
            tlHL.childControlWidth = true; tlHL.childControlHeight = true;
            tlHL.childForceExpandWidth = false; tlHL.childForceExpandHeight = true;

            _deviceNameBtn = CreatePillButton(topLeftDock.transform, "高产梳棉机 +", 19, Owner.ToggleDeviceInfo, out _deviceNameBtnText);
            _deviceNameBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 194;
            _deviceNameBtnText.color = ColWhite;

            var stagePill = CreateGlassPanel(topLeftDock.transform, "TopStagePill", Owner.spPillIdle, ColIdleBtn,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            stagePill.AddComponent<LayoutElement>().preferredWidth = 340;
            var stages = stagePill.AddComponent<HorizontalLayoutGroup>();
            stages.spacing = 3;
            stages.childControlWidth = stages.childControlHeight = true;
            stages.childForceExpandWidth = stages.childForceExpandHeight = true;
            for (int i = 0; i < _stageButtons.Length; i++)
            {
                int stage = i;
                _stageButtons[i] = CreatePillButton(stagePill.transform, "", 17, () =>
                {
                    if (!HasDetailedUnit) Owner.SwitchGenericStage(stage);
                    else if (CurrentProg.Module != (TrainingModule)stage)
                        Owner.SwitchUnitModule((TrainingModule)stage);
                }, out _stageTitles[i]);
                _stageButtons[i].name = "TrainingStage" + i;
            }

            _deviceInfoPopover = BuildDeviceInfoPopover(canvasGo.transform);
            _deviceInfoPopover.SetActive(false);

            // 右上工具栏
            var topRightDock = CreateGlassPanel(canvasGo.transform, "TopRightGlassDock", Owner.spCardGlass, ColGlassBg,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24, -18), new Vector2(668, 64));
            var trHL = topRightDock.AddComponent<HorizontalLayoutGroup>();
            trHL.padding = new RectOffset(10, 10, 8, 8); trHL.spacing = 10;
            trHL.childControlWidth = true; trHL.childControlHeight = true;
            trHL.childForceExpandWidth = false; trHL.childForceExpandHeight = true;

            _topStatusBtn = CreatePillButton(topRightDock.transform, "● 安全 0 违章", 18, OnTopStatusButtonClicked, out _topStatusText);
            _topStatusBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 178;
            _topStatusBg = _topStatusBtn.GetComponent<UIImage>();
            _topStatusText.color = ColMint;

            var toolsBtn = CreatePillButton(topRightDock.transform, "视角工具 +", 18, Owner.ToggleTools, out _toolsToggleBtnText);
            toolsBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 160;
            _toolsToggleBtnText.color = ColWhite;

            var fold = CreatePillButton(topRightDock.transform, "收起操作", 17, () =>
            {
                bool show = !_bottomStackRt.gameObject.activeSelf;
                _bottomStackRt.gameObject.SetActive(show);
                _foldLabel.text = show ? "收起操作" : "展开操作";
            }, out _foldLabel);
            fold.gameObject.AddComponent<LayoutElement>().preferredWidth = 128;

            var backBtn = CreatePillButton(topRightDock.transform, "← 返回厂房", 18, Owner.ExitToFactory, out var backTxt);
            backBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 132;
            backTxt.color = ColWhite;

            _toolsPopover = BuildToolsPopover(canvasGo.transform);
            _toolsPopover.SetActive(false);

            // 底部居中教学面板
            var stackGo = new GameObject("BottomCinemaStack", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            stackGo.transform.SetParent(canvasGo.transform, false);
            _bottomStackRt = stackGo.GetComponent<RectTransform>();
            _bottomStackRt.anchorMin = new Vector2(0.5f, 0f); _bottomStackRt.anchorMax = new Vector2(0.5f, 0f);
            _bottomStackRt.pivot = new Vector2(0.5f, 0f);
            _bottomStackRt.anchoredPosition = new Vector2(0, 22); _bottomStackRt.sizeDelta = new Vector2(1360, 0);

            var stackVL = stackGo.GetComponent<VerticalLayoutGroup>();
            stackVL.spacing = 12; stackVL.childControlWidth = true; stackVL.childControlHeight = true;
            stackVL.childForceExpandWidth = true; stackVL.childForceExpandHeight = false;
            stackVL.childAlignment = TextAnchor.LowerCenter;

            var csf = stackGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _violationBannerGo = CreateGlassPanel(stackGo.transform, "SafetyViolationBanner", Owner.spPillActiveWhite, new Color(0.78f, 0.14f, 0.18f, 0.96f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _violationBannerGo.GetComponent<UIImage>().color = new Color(0.78f, 0.14f, 0.18f, 0.96f);
            _violationBannerGo.AddComponent<LayoutElement>().preferredHeight = 62;
            _violationBannerText = CreateCenteredLabel(_violationBannerGo.transform, "", 20, true, ColWhite);
            _violationBannerGo.SetActive(false);

            _detailsDrawerGo = CreateGlassPanel(stackGo.transform, "ExpandableDetailsDrawer", Owner.spCardGlass, ColGlassBg,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _detailsDrawerGo.AddComponent<LayoutElement>().preferredHeight = 244;

            _unitDetailRoots = new GameObject[3];
            _unitDetailRoots[0] = BuildUnitStage1Details(_detailsDrawerGo.transform);
            _unitDetailRoots[1] = BuildUnitStage2Details(_detailsDrawerGo.transform);
            _unitDetailRoots[2] = BuildUnitStage3Details(_detailsDrawerGo.transform);

            _genDetailRoots = new GameObject[3];
            _genDetailRoots[0] = BuildGenericStage1Details(_detailsDrawerGo.transform);
            _genDetailRoots[1] = BuildGenericStage2Details(_detailsDrawerGo.transform);
            _genDetailRoots[2] = BuildGenericStage3Details(_detailsDrawerGo.transform);
            _detailsDrawerGo.SetActive(false);

            var mainStrip = CreateGlassPanel(stackGo.transform, "MainCinemaStrip", Owner.spCardGlass, ColGlassBg,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var msCsf = mainStrip.AddComponent<ContentSizeFitter>();
            msCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            AddVLayout(mainStrip, 0, new RectOffset(26, 26, 18, 18));

            _unitStripRoots = new GameObject[3];
            _unitStripRoots[0] = BuildUnitStage1Strip(mainStrip.transform);
            _unitStripRoots[1] = BuildUnitStage2Strip(mainStrip.transform);
            _unitStripRoots[2] = BuildUnitStage3Strip(mainStrip.transform);

            _genStripRoots = new GameObject[3];
            _genStripRoots[0] = BuildGenericStage1Strip(mainStrip.transform);
            _genStripRoots[1] = BuildGenericStage2Strip(mainStrip.transform);
            _genStripRoots[2] = BuildGenericStage3Strip(mainStrip.transform);

            BuildRetryDialog(canvasGo.transform);
            return _hudCanvas;
        }

        // 遮罩置于最后一个同级节点，拦截底层工位和相机点击。
        private void BuildRetryDialog(Transform parent)
        {
            _retryDialog = CreateFullChild(parent, "ConfirmStationRetry", 0, 0);
            _retryDialog.AddComponent<UIImage>().color = new Color(0.02f, 0.04f, 0.07f, 0.78f);
            var center = new Vector2(.5f, .5f);
            var panel = CreateGlassPanel(_retryDialog.transform, "RetryPanel", Owner.spCardGlass, ColGlassBg,
                center, center, center, Vector2.zero, new Vector2(536, 224));
            AddVLayout(panel, 14, new RectOffset(28, 28, 24, 24));
            CreateBlockText(panel.transform, "重新实训本工位？", 24, true, ColWhite, 34);
            CreateBlockText(panel.transform, "将清空本工位的学习、排障、答题和违规记录，返回工厂总览。其他工位的进度不变。", 19, false, ColSub, 66);
            var row = CreateHRow(panel.transform, 48, 14);
            CreatePillButton(row.transform, "取消", 18, Owner.CancelRetry, out _);
            var confirm = CreatePillButton(row.transform, "确认重练", 18, Owner.ConfirmRetry, out _);
            SetPillButtonStyle(confirm, true, false);
            _retryDialog.SetActive(false);
        }

        private GameObject BuildToolsPopover(Transform parent)
        {
            var pop = CreateGlassPanel(parent, "ToolsPopover", Owner.spCardGlass, ColGlassBg,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24, -92), new Vector2(342, 314));

            _unitToolsBody = CreateFullChild(pop.transform, "UnitToolsBody", 14, 14);
            AddVLayout(_unitToolsBody, 10, new RectOffset(0, 0, 0, 0));
            _unitToolsHeader = CreateBlockText(_unitToolsBody.transform, "设备视角与剖视工具", 17.5f, true, ColSub, 26);

            var tGrid = new GameObject("ToolsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            tGrid.transform.SetParent(_unitToolsBody.transform, false);
            tGrid.AddComponent<LayoutElement>().preferredHeight = 152;
            var tg = tGrid.GetComponent<GridLayoutGroup>();
            tg.cellSize = new Vector2(152, 44); tg.spacing = new Vector2(10, 10);
            tg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; tg.constraintCount = 2;

            _viewModeButtons = new Button[3];
            _viewModeButtons[0] = CreatePillButton(tGrid.transform, "半剖视", 17.5f, () => Owner.SelectUnitViewMode(TrainARViewMode.Cutaway), out _);
            _viewModeButtons[1] = CreatePillButton(tGrid.transform, "完整外形", 17.5f, () => Owner.SelectUnitViewMode(TrainARViewMode.Solid), out _);
            _viewModeButtons[2] = CreatePillButton(tGrid.transform, "爆炸视图", 17.5f, () => Owner.SelectUnitViewMode(TrainARViewMode.Exploded), out _);
            CreatePillButton(tGrid.transform, "暂停运转", 17.5f, Owner.ToggleUnitPlay, out _playBtnText);
            _doffBtn = CreatePillButton(tGrid.transform, "复位循环", 17.5f, () => { if (HasDetailedUnit) ActiveUnit.TriggerDoffOrResetCycle(); }, out _doffBtnText);
            _styleBtn = CreatePillButton(tGrid.transform, "写实 PBR", 17.5f, Owner.ToggleUnitStyle, out _styleBtnText);

            var resetBtn = CreatePillButton(_unitToolsBody.transform, "复位中心视角 (R)", 17.5f, Owner.ResetCurrentView, out _);
            resetBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;

            var navRow = CreateHRow(_unitToolsBody.transform, 42, 10);
            _unitPrevStationBtn = CreatePillButton(navRow.transform, "← 上一工位", 16.5f, () => Owner.JumpToStation((ActiveStationIndex - 1 + 9) % 9), out _unitPrevStationTxt);
            _unitNextStationBtn = CreatePillButton(navRow.transform, "下一工位 →", 16.5f, () => Owner.JumpToStation((ActiveStationIndex + 1) % 9), out _unitNextStationTxt);

            // 通用工位跳转与视角工具
            _genericToolsBody = CreateFullChild(pop.transform, "GenericToolsBody", 14, 14);
            AddVLayout(_genericToolsBody, 10, new RectOffset(0, 0, 0, 0));
            CreateBlockText(_genericToolsBody.transform, "快速切换全厂 9 大工位", 17.5f, true, ColSub, 26);

            var sGrid = new GameObject("StationJumpGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            sGrid.transform.SetParent(_genericToolsBody.transform, false);
            sGrid.AddComponent<LayoutElement>().preferredHeight = 152;
            var sg = sGrid.GetComponent<GridLayoutGroup>();
            sg.cellSize = new Vector2(110, 44); sg.spacing = new Vector2(8, 10);
            sg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; sg.constraintCount = 3;

            string[] shortLabels = { "01 抓棉", "02 除杂", "03 梳棉", "04 并条", "05 精梳", "06 粗纱", "07 细纱", "08 络筒", "09 立体库" };
            _stationJumpButtons = new Button[9];
            for (int i = 0; i < 9; i++)
            {
                int cap = i;
                _stationJumpButtons[i] = CreatePillButton(sGrid.transform, shortLabels[i], 16.5f, () => Owner.JumpToStation(cap), out _);
            }

            var gActRow = CreateHRow(_genericToolsBody.transform, 42, 10);
            CreatePillButton(gActRow.transform, "复位视角 (R)", 17f, Owner.ResetCurrentView, out _);
            CreatePillButton(gActRow.transform, "自动巡检", 17f, () =>
            {
                if (Owner.cameraRig == null) return;
                if (Owner.cameraRig.CurrentViewMode == CameraViewMode.AutoTour) Owner.cameraRig.FocusStation(ActiveStationIndex, true);
                else Owner.cameraRig.SetViewMode(CameraViewMode.AutoTour);
                if (_autoTourBtnText != null) _autoTourBtnText.text = Owner.cameraRig.CurrentViewMode == CameraViewMode.AutoTour ? "暂停巡检" : "自动巡检";
            }, out _autoTourBtnText);

            return pop;
        }

        private GameObject BuildDeviceInfoPopover(Transform parent)
        {
            var card = CreateGlassPanel(parent, "DeviceInfoPopover", Owner.spCardGlass, ColGlassBg,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24, -92), new Vector2(1140, 742));
            AddVLayout(card, 14, new RectOffset(24, 24, 20, 20));

            var hdr = CreateHRow(card.transform, 42, 12);
            hdr.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _encTitle = CreateBlockText(hdr.transform, "", 24, true, ColWhite, 42);
            _encTitle.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var closeBtn = CreatePillButton(hdr.transform, "收起 ×", 18, () => Owner.SetDeviceInfoOpen(false), out _);
            closeBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 112;

            var cols = CreateHRow(card.transform, 646, 18);

            var leftCol = new GameObject("LeftEncyclopediaCol", typeof(RectTransform));
            leftCol.transform.SetParent(cols.transform, false);
            var lcLe = leftCol.AddComponent<LayoutElement>(); lcLe.preferredWidth = 536; lcLe.flexibleWidth = 1f;
            AddVLayout(leftCol, 14, new RectOffset(0, 0, 0, 0));

            var sec1 = CreateSubCard(leftCol.transform, 232);
            _encSec1Hdr = CreateBlockText(sec1.transform, "", 19.5f, true, ColSky, 30);
            _encSec1Body = CreateBlockText(sec1.transform, "", 17.5f, false, ColSub, 174);
            _encSec1Body.alignment = TextAlignmentOptions.TopLeft; _encSec1Body.lineSpacing = 6f;

            var sec2 = CreateSubCard(leftCol.transform, 400);
            _encSec2Hdr = CreateBlockText(sec2.transform, "", 19.5f, true, ColMint, 30);
            _encSec2Body = CreateBlockText(sec2.transform, "", 17.5f, false, ColWhite, 342);
            _encSec2Body.alignment = TextAlignmentOptions.TopLeft; _encSec2Body.lineSpacing = 6f;

            var rightCol = new GameObject("RightSafetyCol", typeof(RectTransform));
            rightCol.transform.SetParent(cols.transform, false);
            var rcLe = rightCol.AddComponent<LayoutElement>(); rcLe.preferredWidth = 536; rcLe.flexibleWidth = 1f;
            AddVLayout(rightCol, 14, new RectOffset(0, 0, 0, 0));

            var sec3 = CreateSubCard(rightCol.transform, 418);
            _encSec3Hdr = CreateBlockText(sec3.transform, "", 19.5f, true, ColAmber, 30);
            _encSec3Body = CreateBlockText(sec3.transform, "", 17.5f, false, ColWhite, 360);
            _encSec3Body.alignment = TextAlignmentOptions.TopLeft; _encSec3Body.lineSpacing = 6f;

            var sec4 = CreateSubCard(rightCol.transform, 214);
            _encSec4Hdr = CreateBlockText(sec4.transform, "", 19.5f, true, ColDanger, 30);
            _encSec4Body = CreateBlockText(sec4.transform, "", 17.5f, false, ColSub, 156);
            _encSec4Body.alignment = TextAlignmentOptions.TopLeft; _encSec4Body.lineSpacing = 8f;

            return card;
        }

        // 详细设备三阶段面板
        private GameObject BuildUnitStage1Strip(Transform parent)
        {
            var row = CreateHRow(parent, 94, 20);
            row.name = "Unit_Strip_Stage1";
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

            var leftCol = new GameObject("LeftText", typeof(RectTransform));
            leftCol.transform.SetParent(row.transform, false);
            var lLe = leftCol.AddComponent<LayoutElement>(); lLe.flexibleWidth = 1f; lLe.preferredHeight = 92;
            AddVLayout(leftCol, 8, new RectOffset(0, 0, 2, 2));

            var titleLine = CreateHRow(leftCol.transform, 40, 12);
            titleLine.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _s1StripTitle = CreateBlockText(titleLine.transform, "", 25, true, ColWhite, 40);
            _s1StripTitle.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var detBtn = CreatePillButton(titleLine.transform, "查看详情 +", 17.5f, Owner.ToggleDetails, out _s1DetailBtnText);
            detBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 144;

            _s1StripSubtitle = CreateBlockText(leftCol.transform, "", 19.5f, false, ColSub, 40);

            var rightRow = CreateHRow(row.transform, 56, 12);
            var rLe = rightRow.GetComponent<LayoutElement>(); rLe.flexibleWidth = 0f; rLe.preferredWidth = 416;
            _s1PrevBtn = CreatePillButton(rightRow.transform, "← 上一工段", 19, () => Owner.SelectUnitStructureStage(CurrentProg.structIdx - 1), out _);
            _s1NextBtn = CreatePillButton(rightRow.transform, "下一工段 →", 19, OnUnitStructureNext, out _s1NextBtnText);
            SetPillButtonStyle(_s1NextBtn, true, false);
            return row;
        }

        private GameObject BuildUnitStage1Details(Transform parent)
        {
            var wrap = CreateFullChild(parent, "Unit_Details_Stage1", 22, 16);
            var hl = wrap.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 20; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var left = new GameObject("LeftCol", typeof(RectTransform));
            left.transform.SetParent(wrap.transform, false);
            AddVLayout(left, 10, new RectOffset(0, 0, 0, 0));
            CreateBlockText(left.transform, "快速跳转工段 & 物料流向", 18.5f, true, ColSky, 26);

            var gridGo = new GameObject("Grid6", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(left.transform, false);
            gridGo.AddComponent<LayoutElement>().preferredHeight = 104;
            var g = gridGo.GetComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(204, 46); g.spacing = new Vector2(10, 10);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 3;

            _s1StepChips = new Button[6];
            _s1StepChipTexts = new TextMeshProUGUI[6];
            for (int i = 0; i < 6; i++)
            {
                int cap = i;
                _s1StepChips[i] = CreatePillButton(gridGo.transform, $"0{i + 1} 工段", 17.5f, () => Owner.SelectUnitStructureStage(cap), out _s1StepChipTexts[i]);
            }
            var flowBox = CreateSubCard(left.transform, 52);
            _s1DetailFlow = CreateBlockText(flowBox.transform, "", 18.5f, false, ColWhite, 34);
            _s1DetailFlow.alignment = TextAlignmentOptions.Center;

            var right = new GameObject("RightCol", typeof(RectTransform));
            right.transform.SetParent(wrap.transform, false);
            AddVLayout(right, 8, new RectOffset(0, 0, 0, 0));
            CreateBlockText(right.transform, "结构作用与岗位安全红线", 18.5f, true, ColAmber, 26);
            _s1DetailSummary = CreateBlockText(right.transform, "", 18, false, ColSub, 56);
            _s1DetailSafety = CreateBlockText(right.transform, "", 18, false, ColWhite, 108);
            return wrap;
        }

        private GameObject BuildUnitStage2Strip(Transform parent)
        {
            var row = CreateHRow(parent, 94, 18);
            row.name = "Unit_Strip_Stage2";
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

            var leftCol = new GameObject("LeftText", typeof(RectTransform));
            leftCol.transform.SetParent(row.transform, false);
            var lLe = leftCol.AddComponent<LayoutElement>(); lLe.flexibleWidth = 1f; lLe.preferredHeight = 92;
            AddVLayout(leftCol, 8, new RectOffset(0, 0, 2, 2));

            var titleLine = CreateHRow(leftCol.transform, 40, 12);
            titleLine.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _s2StripTitle = CreateBlockText(titleLine.transform, "", 23, true, ColDanger, 40);
            _s2StripTitle.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var detBtn = CreatePillButton(titleLine.transform, "工况 / 详情 +", 17.5f, Owner.ToggleDetails, out _s2DetailBtnText);
            detBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 152;

            _s2StripPrompt = CreateBlockText(leftCol.transform, "", 19, false, ColSub, 40);

            var rightRow = CreateHRow(row.transform, 56, 10);
            var rLe = rightRow.GetComponent<LayoutElement>(); rLe.flexibleWidth = 0f; rLe.preferredWidth = 576;
            _s2StopBtn = CreatePillButton(rightRow.transform, "停机断电", 18.5f, Owner.OnFaultStopOrRestart, out _s2StopText);
            _s2ClearBtn = CreatePillButton(rightRow.transform, "清理处置", 18.5f, Owner.OnFaultPrimaryAction, out _s2ClearText);
            _s2RecoverBtn = CreatePillButton(rightRow.transform, "复位校调", 18.5f, Owner.OnFaultSecondaryAction, out _s2RecoverText);
            _s2AdvanceBtn = CreatePillButton(rightRow.transform, "下工况 B →", 18.5f, OnFaultAdvanceClicked, out _s2AdvanceText);
            return row;
        }

        private GameObject BuildUnitStage2Details(Transform parent)
        {
            var wrap = CreateFullChild(parent, "Unit_Details_Stage2", 22, 16);
            var hl = wrap.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 20; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var left = new GameObject("LeftCol", typeof(RectTransform));
            left.transform.SetParent(wrap.transform, false);
            AddVLayout(left, 10, new RectOffset(0, 0, 0, 0));

            var scRow = CreateHRow(left.transform, 46, 10);
            _s2ScenarioBtns = new Button[3];
            _s2ScenarioTexts = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                int cap = i;
                _s2ScenarioBtns[i] = CreatePillButton(scRow.transform, $"工况 {i + 1}", 17.5f, () =>
                {
                    if (!HasDetailedUnit) return;
                    bool startRed = !ActiveUnit.Profile.faultScenarios[cap].amberShortcutSecondary;
                    Owner.StartUnitFault(cap, startRed, false);
                }, out _s2ScenarioTexts[i]);
            }

            var stRow = CreateHRow(left.transform, 44, 10);
            _s2PrecursorBtn = CreatePillButton(stRow.transform, "前兆预警态 (黄灯)", 17, () => Owner.StartUnitFault(CurrentProg.faultIdx, false, false), out _);
            _s2AlarmBtn = CreatePillButton(stRow.transform, "故障报警态 (红灯)", 17, () => Owner.StartUnitFault(CurrentProg.faultIdx, true, false), out _);
            CreatePillButton(stRow.transform, "重置工况", 17, () => Owner.StartUnitFault(CurrentProg.faultIdx, CurrentProg.escalatedToRed, false), out _);

            var monCard = CreateSubCard(left.transform, 88);
            CreateBlockText(monCard.transform, "HMI 实时看板（工艺单锁定 · 只读）", 16.5f, true, ColSub, 24);
            var monRow = CreateHRow(monCard.transform, 38, 10);
            _s2Mon0 = CreateMonitorChip(monRow.transform, "", ColMint);
            _s2Mon1 = CreateMonitorChip(monRow.transform, "", ColMint);
            _s2Mon2 = CreateMonitorChip(monRow.transform, "", ColMint);

            var right = new GameObject("RightCol", typeof(RectTransform));
            right.transform.SetParent(wrap.transform, false);
            AddVLayout(right, 8, new RectOffset(0, 0, 0, 0));
            _s2DetailFeedback = CreateBlockText(right.transform, "排障进度：0/3 工况 · 安全 0 违章", 18.5f, true, ColSky, 28);
            _s2StepTexts = new TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
                _s2StepTexts[i] = CreateBlockText(right.transform, "", 18.5f, false, ColWhite, 36);
            return wrap;
        }

        private GameObject BuildUnitStage3Strip(Transform parent)
        {
            var col = new GameObject("Unit_Strip_Stage3", typeof(RectTransform));
            col.transform.SetParent(parent, false);
            col.AddComponent<LayoutElement>().preferredHeight = 142;
            AddVLayout(col, 14, new RectOffset(0, 0, 2, 2));

            var topLine = CreateHRow(col.transform, 48, 12);
            topLine.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _s3StripQuestion = CreateBlockText(topLine.transform, "", 23.5f, true, ColWhite, 46);
            _s3StripQuestion.GetComponent<LayoutElement>().flexibleWidth = 1f;

            var detBtn = CreatePillButton(topLine.transform, "剖析 / 成绩 +", 18, Owner.ToggleDetails, out _s3DetailBtnText);
            detBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 158;
            var nextBtn = CreatePillButton(topLine.transform, "下一题 →", 18.5f, OnUnitQuizNext, out _s3NextBtnText);
            nextBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 196;
            _s3NextBtnText.enableWordWrapping = false;
            _s3NextBtnText.enableAutoSizing = true;
            _s3NextBtnText.fontSizeMin = 16;
            _s3NextBtnText.fontSizeMax = 18.5f;
            SetPillButtonStyle(nextBtn, true, false);

            var optRow = CreateHRow(col.transform, 76, 14);
            _s3OptBtns = new Button[3];
            _s3OptTexts = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                int cap = i;
                _s3OptBtns[i] = CreatePillButton(optRow.transform, "", 19.5f, () => Owner.SubmitUnitQuizChoice(cap), out _s3OptTexts[i]);
            }
            return col;
        }

        private GameObject BuildUnitStage3Details(Transform parent)
        {
            var wrap = CreateFullChild(parent, "Unit_Details_Stage3", 22, 16);
            var hl = wrap.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 20; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var left = CreateSubCard(wrap.transform, 200);
            var lLe = left.GetComponent<LayoutElement>(); lLe.preferredWidth = 640; lLe.flexibleWidth = 1f;
            CreateBlockText(left.transform, "安全与工艺原理解析", 19.5f, true, ColAmber, 30);
            _s3DetailExplain = CreateBlockText(left.transform, "", 19, false, ColWhite, 142);

            var right = CreateSubCard(wrap.transform, 200);
            var rLe = right.GetComponent<LayoutElement>(); rLe.preferredWidth = 640; rLe.flexibleWidth = 1f;
            CreateBlockText(right.transform, "上岗安全准入评估单", 19.5f, true, ColMint, 30);
            _s3DetailScore = CreateBlockText(right.transform, "", 19, true, ColWhite, 88);
            var retry = CreatePillButton(right.transform, "重新实训", 18, Owner.RequestRetry, out _);
            retry.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
            SetPillButtonStyle(retry, true, false);
            return wrap;
        }

        // 通用设备三阶段面板
        private GameObject BuildGenericStage1Strip(Transform parent)
        {
            var row = CreateHRow(parent, 94, 20);
            row.name = "Gen_Strip_Stage1";
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

            var leftCol = new GameObject("LeftText", typeof(RectTransform));
            leftCol.transform.SetParent(row.transform, false);
            var lLe = leftCol.AddComponent<LayoutElement>(); lLe.flexibleWidth = 1f; lLe.preferredHeight = 92;
            AddVLayout(leftCol, 8, new RectOffset(0, 0, 2, 2));

            var titleLine = CreateHRow(leftCol.transform, 40, 12);
            titleLine.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _g1StripTitle = CreateBlockText(titleLine.transform, "01 · 工艺核心要点", 25, true, ColWhite, 40);
            _g1StripTitle.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var detBtn = CreatePillButton(titleLine.transform, "查看详情 +", 17.5f, Owner.ToggleDetails, out _g1DetailBtnText);
            detBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 144;

            _g1StripSubtitle = CreateBlockText(leftCol.transform, "", 19.5f, false, ColSub, 40);

            var rightRow = CreateHRow(row.transform, 56, 12);
            var rLe = rightRow.GetComponent<LayoutElement>(); rLe.flexibleWidth = 0f; rLe.preferredWidth = 428;
            _g1PrevBtn = CreatePillButton(rightRow.transform, "← 上一要点", 19, () => Owner.SelectGenericKeyPoint(_genericKeyPointIdx - 1), out _);
            _g1NextBtn = CreatePillButton(rightRow.transform, "下一要点 →", 19, OnGenericPointNext, out _g1NextBtnText);
            SetPillButtonStyle(_g1NextBtn, true, false);
            return row;
        }

        private GameObject BuildGenericStage1Details(Transform parent)
        {
            var wrap = CreateFullChild(parent, "Gen_Details_Stage1", 22, 16);
            var hl = wrap.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 20; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var left = new GameObject("LeftCol", typeof(RectTransform));
            left.transform.SetParent(wrap.transform, false);
            var lLe = left.AddComponent<LayoutElement>(); lLe.preferredWidth = 640; lLe.flexibleWidth = 1f;
            AddVLayout(left, 12, new RectOffset(0, 0, 0, 0));
            CreateBlockText(left.transform, "快速切换要点 & 物料演变流向", 18.5f, true, ColSky, 26);

            var chipRow = CreateHRow(left.transform, 48, 10);
            _g1PointChips = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int cap = i;
                _g1PointChips[i] = CreatePillButton(chipRow.transform, $"0{i + 1} 核心要点", 17.5f, () => Owner.SelectGenericKeyPoint(cap), out _);
            }

            var flowBox = CreateSubCard(left.transform, 56);
            _g1DetailFlow = CreateBlockText(flowBox.transform, "", 19f, false, ColWhite, 36);
            _g1DetailFlow.alignment = TextAlignmentOptions.Center;
            _g1DetailGoal = CreateBlockText(left.transform, "", 17.5f, false, ColSub, 56);

            var right = CreateSubCard(wrap.transform, 200);
            var rLe = right.GetComponent<LayoutElement>(); rLe.preferredWidth = 640; rLe.flexibleWidth = 1f;
            CreateBlockText(right.transform, "工序完整原理解析", 19f, true, ColAmber, 28);
            _g1DetailSummary = CreateBlockText(right.transform, "", 18.5f, false, ColWhite, 152);
            _g1DetailSummary.lineSpacing = 6f;
            return wrap;
        }

        private GameObject BuildGenericStage2Strip(Transform parent)
        {
            var row = CreateHRow(parent, 94, 18);
            row.name = "Gen_Strip_Stage2";
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

            var leftCol = new GameObject("LeftText", typeof(RectTransform));
            leftCol.transform.SetParent(row.transform, false);
            var lLe = leftCol.AddComponent<LayoutElement>(); lLe.flexibleWidth = 1f; lLe.preferredHeight = 92;
            AddVLayout(leftCol, 8, new RectOffset(0, 0, 2, 2));

            var titleLine = CreateHRow(leftCol.transform, 40, 12);
            titleLine.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _g2StripTitle = CreateBlockText(titleLine.transform, "● 在线运行 · 设备实时遥测", 23.5f, true, ColWhite, 40);
            _g2StripTitle.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var detBtn = CreatePillButton(titleLine.transform, "参数 / 规格 +", 17.5f, Owner.ToggleDetails, out _g2DetailBtnText);
            detBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 152;

            _g2StripTelemetry = CreateBlockText(leftCol.transform, "", 19f, false, ColSub, 40);

            var rightRow = CreateHRow(row.transform, 56, 10);
            var rLe = rightRow.GetComponent<LayoutElement>(); rLe.flexibleWidth = 0f; rLe.preferredWidth = 532;
            _g2ToggleRunBtn = CreatePillButton(rightRow.transform, "远程停机", 18.5f, OnTopStatusButtonClicked, out _g2ToggleRunText);
            CreatePillButton(rightRow.transform, "← 返回原理", 18.5f, () => Owner.SwitchGenericStage(0), out _);
            var nextBtn = CreatePillButton(rightRow.transform, "进入考核 →", 18.5f, () => Owner.SwitchGenericStage(2), out _);
            SetPillButtonStyle(nextBtn, true, false);
            return row;
        }

        private GameObject BuildGenericStage2Details(Transform parent)
        {
            var wrap = CreateFullChild(parent, "Gen_Details_Stage2", 22, 16);
            var hl = wrap.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 20; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var left = CreateSubCard(wrap.transform, 200);
            var lLe = left.GetComponent<LayoutElement>(); lLe.preferredWidth = 640; lLe.flexibleWidth = 1f;
            CreateBlockText(left.transform, "实时数字孪生遥测仪表", 19f, true, ColSky, 28);
            CreateTelemetryBarRow(left.transform, "工作转速", ColSky, out _g2RpmVal, out _g2RpmBar);
            CreateTelemetryBarRow(left.transform, "电机温度", ColAmber, out _g2TempVal, out _g2TempBar);
            CreateTelemetryBarRow(left.transform, "实时负荷与功耗", ColMint, out _g2LoadVal, out _g2LoadBar);

            var right = CreateSubCard(wrap.transform, 200);
            var rLe = right.GetComponent<LayoutElement>(); rLe.preferredWidth = 640; rLe.flexibleWidth = 1f;
            CreateBlockText(right.transform, "设备额定技术规格参数", 19f, true, ColMint, 28);
            _g2SpecsText = CreateBlockText(right.transform, "", 18f, false, ColWhite, 152);
            _g2SpecsText.lineSpacing = 6f;
            return wrap;
        }

        private GameObject BuildGenericStage3Strip(Transform parent)
        {
            var col = new GameObject("Gen_Strip_Stage3", typeof(RectTransform));
            col.transform.SetParent(parent, false);
            col.AddComponent<LayoutElement>().preferredHeight = 142;
            AddVLayout(col, 14, new RectOffset(0, 0, 2, 2));

            var topLine = CreateHRow(col.transform, 48, 12);
            topLine.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _g3StripQuestion = CreateBlockText(topLine.transform, "", 23.5f, true, ColWhite, 46);
            _g3StripQuestion.GetComponent<LayoutElement>().flexibleWidth = 1f;

            var detBtn = CreatePillButton(topLine.transform, "剖析 / 进度 +", 18, Owner.ToggleDetails, out _g3DetailBtnText);
            detBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 158;
            var nextBtn = CreatePillButton(topLine.transform, "下一工位 →", 18.5f, () => Owner.JumpToStation((ActiveStationIndex + 1) % 9), out _g3NextBtnText);
            nextBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 182;
            SetPillButtonStyle(nextBtn, true, false);

            var optRow = CreateHRow(col.transform, 76, 14);
            _g3OptBtns = new Button[3];
            _g3OptTexts = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                int cap = i;
                _g3OptBtns[i] = CreatePillButton(optRow.transform, "", 19.5f, () => Owner.SubmitGenericQuizChoice(cap), out _g3OptTexts[i]);
            }
            return col;
        }

        private GameObject BuildGenericStage3Details(Transform parent)
        {
            var wrap = CreateFullChild(parent, "Gen_Details_Stage3", 22, 16);
            var hl = wrap.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 20; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var left = CreateSubCard(wrap.transform, 200);
            var lLe = left.GetComponent<LayoutElement>(); lLe.preferredWidth = 640; lLe.flexibleWidth = 1f;
            CreateBlockText(left.transform, "工艺考点原理解析", 19.5f, true, ColAmber, 30);
            _g3DetailExplain = CreateBlockText(left.transform, "", 19, false, ColWhite, 142);

            var right = CreateSubCard(wrap.transform, 200);
            var rLe = right.GetComponent<LayoutElement>(); rLe.preferredWidth = 640; rLe.flexibleWidth = 1f;
            CreateBlockText(right.transform, "全厂 9 大工序学习档案", 19.5f, true, ColMint, 30);
            _g3DetailProgress = CreateBlockText(right.transform, "", 19, true, ColWhite, 142);
            return wrap;
        }

        // 基础控件与布局工具
        private void CreateTelemetryBarRow(Transform parent, string label, Color barColor, out TextMeshProUGUI valTxt, out UIImage fillImg)
        {
            var block = new GameObject("TelRow", typeof(RectTransform));
            block.transform.SetParent(parent, false);
            block.AddComponent<LayoutElement>().preferredHeight = 44;
            AddVLayout(block, 4, new RectOffset(0, 0, 0, 0));

            var hdr = CreateHRow(block.transform, 24, 8);
            CreateBlockText(hdr.transform, label, 17f, false, ColSub, 24);
            valTxt = CreateBlockText(hdr.transform, "0", 17.5f, true, ColWhite, 24);
            valTxt.alignment = TextAlignmentOptions.MidlineRight;

            var track = new GameObject("Track", typeof(RectTransform), typeof(UIImage));
            track.transform.SetParent(block.transform, false);
            track.AddComponent<LayoutElement>().preferredHeight = 10;
            var tImg = track.GetComponent<UIImage>();
            if (Owner.spBarPill != null) { tImg.sprite = Owner.spBarPill; tImg.type = UIImage.Type.Sliced; }
            tImg.color = ColTrack;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(UIImage));
            fill.transform.SetParent(track.transform, false);
            var frt = fill.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            fillImg = fill.GetComponent<UIImage>();
            if (Owner.spBarPill != null) fillImg.sprite = Owner.spBarPill;
            fillImg.type = UIImage.Type.Filled;
            fillImg.fillMethod = UIImage.FillMethod.Horizontal;
            fillImg.color = barColor;
            fillImg.fillAmount = 0.72f;
        }

        private GameObject CreateGlassPanel(Transform parent, string name, Sprite sprite, Color fallbackCol,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UIImage));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            SetCardSprite(go.GetComponent<UIImage>(), sprite, fallbackCol);
            return go;
        }

        private GameObject CreateFullChild(Transform parent, string name, int padH, int padV)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padH, padV); rt.offsetMax = new Vector2(-padH, -padV);
            return go;
        }

        private GameObject CreateSubCard(Transform parent, float height)
        {
            var go = new GameObject("SubCard", typeof(RectTransform), typeof(UIImage));
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().preferredHeight = height;
            SetCardSprite(go.GetComponent<UIImage>(), Owner.spSubcard, ColSubcardBg);
            AddVLayout(go, 6, new RectOffset(14, 14, 10, 10));
            return go;
        }

        private GameObject CreateHRow(Transform parent, float height, float spacing)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().preferredHeight = height;
            var hl = go.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = spacing; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            hl.childAlignment = TextAnchor.MiddleCenter;
            return go;
        }

        private static void AddVLayout(GameObject go, float spacing, RectOffset pad)
        {
            var vl = go.GetComponent<VerticalLayoutGroup>() ?? go.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing; vl.padding = pad;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
        }

        private TextMeshProUGUI CreateBlockText(Transform parent, string text, float size, bool bold, Color col, float height)
        {
            var go = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().preferredHeight = height;
            var t = go.GetComponent<TextMeshProUGUI>();
            ApplyFont(t, bold);
            t.text = text; t.fontSize = size; t.color = col;
            t.enableWordWrapping = true;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.lineSpacing = 4f;
            return t;
        }

        private TextMeshProUGUI CreateCenteredLabel(Transform parent, string text, float size, bool bold, Color col)
        {
            var go = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12, 2); rt.offsetMax = new Vector2(-12, -2);
            var t = go.GetComponent<TextMeshProUGUI>();
            ApplyFont(t, bold);
            t.text = text; t.fontSize = size; t.color = col;
            t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = false;
            return t;
        }

        private TextMeshProUGUI CreateMonitorChip(Transform parent, string text, Color col)
        {
            var go = new GameObject("Chip", typeof(RectTransform), typeof(UIImage));
            go.transform.SetParent(parent, false);
            SetCardSprite(go.GetComponent<UIImage>(), Owner.spSubcard, new Color(0.06f, 0.10f, 0.16f, 0.94f));
            return CreateCenteredLabel(go.transform, text, 17, true, col);
        }

        private Button CreatePillButton(Transform parent, string label, float size, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI textRef)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(UIImage), typeof(Button));
            go.transform.SetParent(parent, false);
            SetCardSprite(go.GetComponent<UIImage>(), Owner.spPillIdle, ColIdleBtn);
            var btn = go.GetComponent<Button>();
            IndustrialUITheme.ButtonFeedback(btn);
            btn.targetGraphic = go.GetComponent<UIImage>();
            if (onClick != null) btn.onClick.AddListener(onClick);

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(go.transform, false);
            var rt = tGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12, 4); rt.offsetMax = new Vector2(-12, -4);
            textRef = tGo.GetComponent<TextMeshProUGUI>();
            ApplyFont(textRef, true);
            textRef.text = label; textRef.fontSize = size; textRef.color = ColWhite;
            textRef.alignment = TextAlignmentOptions.Center;
            textRef.enableWordWrapping = true;
            return btn;
        }

        private void ApplyFont(TextMeshProUGUI t, bool bold)
        {
            EnsureCrispFontMaterials();
            if (bold && Owner.uiFontBold != null)
            {
                t.font = Owner.uiFontBold;
                if (_crispBoldMat != null) t.fontMaterial = _crispBoldMat;
            }
            else if (Owner.uiFont != null)
            {
                t.font = Owner.uiFont;
                if (_crispRegularMat != null) t.fontMaterial = _crispRegularMat;
            }
            t.fontStyle = FontStyles.Normal;
        }

        protected static void SetCardSprite(UIImage img, Sprite sp, Color fallback)
        {
            if (img == null) return;
            if (sp != null) { img.sprite = sp; img.type = UIImage.Type.Sliced; img.color = Color.white; }
            else { img.sprite = null; img.color = fallback; }
        }

        protected void SetPillButtonStyle(Button btn, bool active, bool completed)
        {
            if (btn == null) return;
            var img = btn.GetComponent<UIImage>();
            var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (active) { SetCardSprite(img, Owner.spPillActiveSky, ColSky); if (txt != null) txt.color = ColWhite; }
            else if (completed) { SetCardSprite(img, Owner.spPillGreen, new Color(0.14f, 0.46f, 0.36f, 0.92f)); if (txt != null) txt.color = ColWhite; }
            else { SetCardSprite(img, Owner.spPillIdle, ColIdleBtn); if (txt != null) txt.color = ColSub; }
        }

        protected static void SetQuizOptionColor(Button btn, Sprite sp, Color fallback)
        {
            if (btn == null) return;
            SetCardSprite(btn.GetComponent<UIImage>(), sp, fallback);
            var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.color = ColWhite;
        }
    }
}
