using System;
using CNC.DigitalTwin;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIImage = UnityEngine.UI.Image;

namespace CNC.FactoryUpgrade
{
    public enum BatchMaterialForm
    {
        CottonBale,
        FlyingFlock,
        SliverCan,
        RovingBobbin,
        SpinningCop,
        YarnCone,
        PalletBox
    }

    /// <summary>追踪演示批次 BATCH-2026-001。沿九个工位与八段物流组成的路线插值镜头和物料形态，不代表实际生产批次。</summary>
    public class BatchJourneyController : MonoBehaviour
    {
        public static BatchJourneyController Instance { get; private set; }

        [Header("Scene Core References")]
        public Camera targetCamera;
        public CameraRigManager cameraRig;
        public DigitalTwinHUD factoryHud;
        public MachineRaycaster machineRaycaster;
        public FullLineMaterialFlowManager flowManager;

        [Header("Crisp SDF Fonts (72pt Noto Sans SC)")]
        public TMP_FontAsset uiFont;
        public TMP_FontAsset uiFontBold;

        [Header("Industrial controls")]
        public Sprite spCardGlass;
        public Sprite spPillGlass;
        public Sprite spPillActiveSky;
        public Sprite spPillActiveWhite;
        public Sprite spPillIdle;
        public Sprite spBarPill;

        [Header("Holographic Batch Tracer Materials")]
        public Material matLaserCyan;
        public Material matCottonFleece;
        public Material matRovingCream;
        public Material matBaleWrap;
        public Material matSliverCan;
        public Material matAccentTeal;
        public Material matSafetyYellow;

        public bool IsActive { get; private set; }
        public bool IsPaused { get; private set; }
        public int ActiveStationIndex { get; private set; } = -1;
        public int ActiveSegmentIndex { get; private set; }
        public float NormalizedProgress { get; private set; }
        public float PlaybackSpeed => _speeds[_speedIdx];
        public Canvas HudCanvas => _hudCanvas;

        private struct JourneySegment
        {
            public int stationIndex;
            public bool isLogisticsLink;
            public string phaseTag;
            public string title;
            public string transformBadge;
            public string subtitle;
            public BatchMaterialForm form;
            public float durationSec;
            public Vector3[] waypoints;
            public Vector3 camOffsetStart;
            public Vector3 camOffsetEnd;
            public Vector3 lookOffset;
            public float minCamY;
            public float maxCamY;
        }

        private JourneySegment[] _segments;
        private float[] _segStartNorm;
        private float[] _segEndNorm;
        private float _totalDuration = 1f;
        private readonly float[] _speeds = { 1.0f, 2.0f, 4.0f };
        private int _speedIdx = 0;

        // 跟随镜头的平滑参数
        private Vector3 _curCamPos;
        private Vector3 _curLookAt;
        private float _userYawOffset;
        private bool _cameraInitialized;

        // 批次标记与物料模型
        private GameObject _tracerRoot;
        private Transform _outerRingTf;
        private Transform _innerRingTf;
        private Transform _beamTf;
        private Transform _coreAnchor;
        private Light _tracerLight;
        private GameObject[] _formMeshes;
        private BatchMaterialForm _currentForm = (BatchMaterialForm)(-1);

        // 追踪控制面板
        private Canvas _hudCanvas;
        private GameObject _hudRoot;
        private bool _uiBuilt;
        private Material _crispRegMat;
        private Material _crispBoldMat;
        private TextMeshProUGUI _topPhaseBadge;
        private TextMeshProUGUI _btnPauseText;
        private TextMeshProUGUI _btnSpeedText;
        private TextMeshProUGUI _botTitleText;
        private TextMeshProUGUI _botTransformBadge;
        private TextMeshProUGUI _botProgressPctText;
        private TextMeshProUGUI _botSubtitleText;
        private UIImage _botProgressFill;
        private Button[] _stationJumpBtns;
        private TextMeshProUGUI[] _stationJumpTxts;

        private static readonly string[] StationChipLabels =
            { "01 抓棉", "02 除杂", "03 梳棉", "04 并条", "05 精梳", "06 粗纱", "07 细纱", "08 络筒", "09 立体库" };

        private static readonly Color ColWhite = IndustrialUITheme.Text;
        private static readonly Color ColSub = IndustrialUITheme.Secondary;
        private static readonly Color ColSky = IndustrialUITheme.Accent;
        private static readonly Color ColMint = IndustrialUITheme.Normal;
        private static readonly Color ColDark = new Color(0.05f, 0.08f, 0.14f, 1f);
        private static readonly Color ColGlassBg = IndustrialUITheme.Surface;
        private static readonly Color ColIdleBtn = IndustrialUITheme.Raised;

        private void Awake()
        {
            Instance = this;
            ResolveFallbackRefs();
            BuildJourneySegments();
        }

        private void OnDestroy()
        {
            if (_crispRegMat != null) Destroy(_crispRegMat);
            if (_crispBoldMat != null) Destroy(_crispBoldMat);
        }

        private void ResolveFallbackRefs()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (cameraRig == null) cameraRig = CameraRigManager.Instance ?? FindObjectOfType<CameraRigManager>(true);
            if (factoryHud == null) factoryHud = DigitalTwinHUD.Instance ?? FindObjectOfType<DigitalTwinHUD>(true);
            if (machineRaycaster == null) machineRaycaster = MachineRaycaster.Instance ?? FindObjectOfType<MachineRaycaster>(true);
            if (flowManager == null) flowManager = FullLineMaterialFlowManager.Instance ?? FindObjectOfType<FullLineMaterialFlowManager>(true);

            // 未单独配置时沿用单机界面的字体与图集
            var uHud = UnifiedSingleMachineHUD.Instance ?? FindObjectOfType<UnifiedSingleMachineHUD>(true);
            if (uHud != null)
            {
                if (uiFont == null) uiFont = uHud.uiFont;
                if (uiFontBold == null) uiFontBold = uHud.uiFontBold;
                if (spCardGlass == null) spCardGlass = uHud.spCardGlass;
                if (spPillGlass == null) spPillGlass = uHud.spPillGlass;
                if (spPillActiveSky == null) spPillActiveSky = uHud.spPillActiveSky;
                if (spPillActiveWhite == null) spPillActiveWhite = uHud.spPillActiveWhite;
                if (spPillIdle == null) spPillIdle = uHud.spPillIdle;
                if (spBarPill == null) spBarPill = uHud.spBarPill;
            }
        }

        // 17 段路径按工位、物流交替编排，索引从 0 开始
        private void BuildJourneySegments()
        {
            _segments = new JourneySegment[]
            {
                // ST-01 抓棉机
                new JourneySegment
                {
                    stationIndex = 0, isLogisticsLink = false,
                    phaseTag = "阶段 1/9 · 加工工段",
                    title = "ST-01 往复抓棉机 · 逐层开松混棉",
                    transformBadge = "原棉包 → 细小棉束",
                    subtitle = "高速打手沿棉包阵列往复剥取薄层细小棉束，并由负压吸风罩向上抽吸",
                    form = BatchMaterialForm.CottonBale,
                    durationSec = 5.5f,
                    waypoints = new[]
                    {
                        new Vector3(177.2f, 3.4f, 126.0f),
                        new Vector3(176.8f, 4.6f, 114.5f),
                        new Vector3(175.0f, 9.8f, 99.0f)
                    },
                    camOffsetStart = new Vector3(-22f, 10.5f, 16f),
                    camOffsetEnd   = new Vector3(-20f, 10.0f, 12f),
                    lookOffset     = new Vector3(0f, 0.8f, 0f),
                    minCamY = 6.5f, maxCamY = 22.0f
                },
                // 链路 1，负压吸棉风管
                new JourneySegment
                {
                    stationIndex = 0, isLogisticsLink = true,
                    phaseTag = "物流段 Link 1 · 高架透明气力输棉管",
                    title = "高架透明风管 · 负压气力飞棉输送",
                    transformBadge = "开松棉束 → 负压风管直达",
                    subtitle = "棉束在 -600 Pa 负压气流驱动下沿高架透明亚克力输棉风管飞速直达 ST-02 除杂机",
                    form = BatchMaterialForm.FlyingFlock,
                    durationSec = 6.0f,
                    waypoints = new[]
                    {
                        new Vector3(174.6f, 10.8f, 98.3f),
                        new Vector3(174.6f, 16.4f, 98.3f),
                        new Vector3(174.6f, 16.4f, 54.0f),
                        new Vector3(149.4f, 16.4f, 54.0f),
                        new Vector3(149.4f, 16.4f, 23.7f),
                        new Vector3(149.4f, 11.2f, 23.7f)
                    },
                    camOffsetStart = new Vector3(-22f, 4.8f, 14f),
                    camOffsetEnd   = new Vector3(-16f, 5.2f, 18f),
                    lookOffset     = new Vector3(0f, -0.4f, 0f),
                    minCamY = 12.0f, maxCamY = 22.8f
                },
                // ST-02 重杂分离
                new JourneySegment
                {
                    stationIndex = 1, isLogisticsLink = false,
                    phaseTag = "阶段 2/9 · 加工工段",
                    title = "ST-02 重杂除杂机 · 多级打击除杂",
                    transformBadge = "含杂棉束 → 洁净开松棉",
                    subtitle = "惯性重力分选排除金属石块，多级角钉打手与尘棒协同清除棉籽壳与碎叶",
                    form = BatchMaterialForm.FlyingFlock,
                    durationSec = 5.0f,
                    waypoints = new[]
                    {
                        new Vector3(149.0f, 9.6f, 23.7f),
                        new Vector3(144.5f, 6.2f, 23.7f),
                        new Vector3(139.8f, 10.2f, 23.7f)
                    },
                    camOffsetStart = new Vector3(4f, 7.2f, 18f),
                    camOffsetEnd   = new Vector3(-4f, 7.5f, 17f),
                    lookOffset     = new Vector3(0f, 0.5f, 0f),
                    minCamY = 6.5f, maxCamY = 21.5f
                },
                // 链路 2，输棉风管
                new JourneySegment
                {
                    stationIndex = 1, isLogisticsLink = true,
                    phaseTag = "物流段 Link 2 · 除杂-梳棉风管",
                    title = "清梳联密闭风管 · 稳压喂入梳棉箱",
                    transformBadge = "洁净棉束 → 梳棉机喂棉箱",
                    subtitle = "清梳联管道将洁净棉束连续稳压送入 ST-03 高产梳棉机喂棉箱顶部",
                    form = BatchMaterialForm.FlyingFlock,
                    durationSec = 4.2f,
                    waypoints = new[]
                    {
                        new Vector3(139.6f, 11.0f, 23.7f),
                        new Vector3(139.6f, 14.2f, 23.7f),
                        new Vector3(153.3f, 14.2f, 34.0f),
                        new Vector3(153.3f, 14.2f, 44.5f),
                        new Vector3(153.3f, 9.65f, 44.5f)
                    },
                    camOffsetStart = new Vector3(-16f, 5.0f, 16f),
                    camOffsetEnd   = new Vector3(-14f, 5.2f, 18f),
                    lookOffset     = new Vector3(0f, -0.3f, 0f),
                    minCamY = 10.0f, maxCamY = 22.5f
                },
                // ST-03 梳棉机
                new JourneySegment
                {
                    stationIndex = 2, isLogisticsLink = false,
                    phaseTag = "阶段 3/9 · 核心工段",
                    title = "ST-03 高产梳棉机 · 单纤分梳凝聚成条",
                    transformBadge = "洁净棉束 → 梳棉生条筒",
                    subtitle = "主锡林与 26 块回转盖板精细分梳去除棉结短绒，经道夫与圈条器盘叠成生条筒",
                    form = BatchMaterialForm.SliverCan,
                    durationSec = 6.0f,
                    waypoints = new[]
                    {
                        new Vector3(153.0f, 7.6f, 44.5f),
                        new Vector3(148.0f, 6.4f, 44.5f),
                        new Vector3(141.2f, 4.2f, 44.5f)
                    },
                    camOffsetStart = new Vector3(5f, 6.2f, 17f),
                    camOffsetEnd   = new Vector3(-7f, 6.0f, 16f),
                    lookOffset     = new Vector3(0f, 0.5f, 0f),
                    minCamY = 6.5f, maxCamY = 21.0f
                },
                // 链路 3，生条筒转运
                new JourneySegment
                {
                    stationIndex = 2, isLogisticsLink = true,
                    phaseTag = "物流段 Link 3 · 生条筒智能 AGV",
                    title = "地面双筒 AGV · 自动转运梳棉生条",
                    transformBadge = "生条筒 → 地面 AGV 输送",
                    subtitle = "激光导航条筒 AGV 沿地面荧光导引路径将满装梳棉生条筒自动转运至 ST-04 喂条架",
                    form = BatchMaterialForm.SliverCan,
                    durationSec = 4.8f,
                    waypoints = new[]
                    {
                        new Vector3(141.0f, 3.0f, 52.0f),
                        new Vector3(122.5f, 3.0f, 52.0f),
                        new Vector3(122.5f, 3.0f, 89.0f)
                    },
                    camOffsetStart = new Vector3(-14f, 9.2f, 14f),
                    camOffsetEnd   = new Vector3(-16f, 8.8f, -12f),
                    lookOffset     = new Vector3(0f, 0.4f, 0f),
                    minCamY = 6.5f, maxCamY = 21.0f
                },
                // ST-04 并条机
                new JourneySegment
                {
                    stationIndex = 3, isLogisticsLink = false,
                    phaseTag = "阶段 4/9 · 加工工段",
                    title = "ST-04 末道并条机 · 8根并合自调匀整",
                    transformBadge = "多根生条 → 高均匀熟条",
                    subtitle = "多根生条并合牵伸拉直弯钩纤维，凹凸罗拉毫秒级闭环自调匀整保障熟条定量均匀",
                    form = BatchMaterialForm.SliverCan,
                    durationSec = 5.2f,
                    waypoints = new[]
                    {
                        new Vector3(122.5f, 4.4f, 96.0f),
                        new Vector3(122.5f, 5.4f, 108.0f),
                        new Vector3(122.5f, 4.2f, 122.0f)
                    },
                    camOffsetStart = new Vector3(18f, 7.6f, -8f),
                    camOffsetEnd   = new Vector3(17f, 7.6f, 9f),
                    lookOffset     = new Vector3(0f, 0.6f, 0f),
                    minCamY = 6.5f, maxCamY = 21.5f
                },
                // 链路 4，熟条筒转运
                new JourneySegment
                {
                    stationIndex = 3, isLogisticsLink = true,
                    phaseTag = "物流段 Link 4 · 熟条筒智能 AGV",
                    title = "横跨主通道 AGV · 熟条转运至精梳工段",
                    transformBadge = "匀整熟条筒 → AGV 跨廊转运",
                    subtitle = "满装熟条筒经主通道北向转向西行，无缝对接 ST-05 高速精梳机 8 眼喂入区",
                    form = BatchMaterialForm.SliverCan,
                    durationSec = 5.0f,
                    waypoints = new[]
                    {
                        new Vector3(122.5f, 3.0f, 162.0f),
                        new Vector3(122.5f, 3.0f, 184.0f),
                        new Vector3(64.0f, 3.0f, 184.0f)
                    },
                    camOffsetStart = new Vector3(14f, 10.0f, -16f),
                    camOffsetEnd   = new Vector3(14f, 9.8f, -16f),
                    lookOffset     = new Vector3(0f, 0.4f, 0f),
                    minCamY = 6.8f, maxCamY = 22.0f
                },
                // ST-05 高速精梳机
                new JourneySegment
                {
                    stationIndex = 4, isLogisticsLink = false,
                    phaseTag = "阶段 5/9 · 加工工段",
                    title = "ST-05 高速精梳机 · 8眼钳板精梳去短绒",
                    transformBadge = "并条熟条 → 优质精梳条",
                    subtitle = "8 眼钳板与锡林梳针 550 钳次/分周期精梳，精准剔除 16mm 以下短绒大幅提升成纱光泽",
                    form = BatchMaterialForm.SliverCan,
                    durationSec = 5.2f,
                    waypoints = new[]
                    {
                        new Vector3(61.5f, 5.2f, 196.0f),
                        new Vector3(54.0f, 5.6f, 196.0f),
                        new Vector3(44.0f, 4.4f, 196.0f)
                    },
                    camOffsetStart = new Vector3(6f, 7.2f, -18f),
                    camOffsetEnd   = new Vector3(-6f, 7.2f, -17f),
                    lookOffset     = new Vector3(0f, 0.6f, 0f),
                    minCamY = 6.5f, maxCamY = 21.5f
                },
                // 链路 5，精梳条筒转运
                new JourneySegment
                {
                    stationIndex = 4, isLogisticsLink = true,
                    phaseTag = "物流段 Link 5 · 精梳条筒 AGV",
                    title = "精梳条 AGV · 南下喂入粗纱机后排条架",
                    transformBadge = "精梳条筒 → 粗纱喂入区",
                    subtitle = "高整齐度精梳棉条由 AGV 经中部联络通道南下送抵 ST-06 电脑粗纱机喂条区",
                    form = BatchMaterialForm.SliverCan,
                    durationSec = 4.6f,
                    waypoints = new[]
                    {
                        new Vector3(41.0f, 3.0f, 196.0f),
                        new Vector3(41.0f, 3.0f, 182.0f),
                        new Vector3(62.5f, 3.0f, 182.0f),
                        new Vector3(62.5f, 3.0f, 132.0f)
                    },
                    camOffsetStart = new Vector3(14f, 9.8f, -14f),
                    camOffsetEnd   = new Vector3(15f, 9.2f, 12f),
                    lookOffset     = new Vector3(0f, 0.4f, 0f),
                    minCamY = 6.8f, maxCamY = 22.0f
                },
                // ST-06 粗纱机
                new JourneySegment
                {
                    stationIndex = 5, isLogisticsLink = false,
                    phaseTag = "阶段 6/9 · 加工工段",
                    title = "ST-06 电脑粗纱机 · 牵伸加捻卷绕成粗纱管",
                    transformBadge = "精梳棉条 → 满装粗纱管",
                    subtitle = "经四罗拉牵伸与高速悬锭锭翼加捻，精梳条被卷绕为紧实均匀的奶白色粗纱管并自动落纱挂轨",
                    form = BatchMaterialForm.RovingBobbin,
                    durationSec = 5.4f,
                    waypoints = new[]
                    {
                        new Vector3(53.0f, 5.4f, 132.0f),
                        new Vector3(45.9f, 5.8f, 132.0f),
                        new Vector3(44.5f, 13.5f, 144.0f)
                    },
                    camOffsetStart = new Vector3(-18f, 7.0f, 12f),
                    camOffsetEnd   = new Vector3(-16f, 5.5f, 18f),
                    lookOffset     = new Vector3(0f, 0.4f, 0f),
                    minCamY = 6.5f, maxCamY = 22.0f
                },
                // 链路 6，粗纱高架吊轨
                new JourneySegment
                {
                    stationIndex = 5, isLogisticsLink = true,
                    phaseTag = "物流段 Link 6 · 粗细联高架悬挂吊轨",
                    title = "粗细联高架吊轨 · 24列粗纱管空中列阵直飞细纱",
                    transformBadge = "满装粗纱管 → 空中吊轨跨通道直达",
                    subtitle = "全自动粗细联空中环轨将成列奶白粗纱管凌空跨越多条车间通道，精准空投至 ST-07 细纱吊锭",
                    form = BatchMaterialForm.RovingBobbin,
                    durationSec = 5.6f,
                    waypoints = new[]
                    {
                        new Vector3(44.5f, 13.5f, 144.0f),
                        new Vector3(14.0f, 13.5f, 144.0f),
                        new Vector3(-16.2f, 13.5f, 144.0f)
                    },
                    camOffsetStart = new Vector3(10f, 5.0f, 20f),
                    camOffsetEnd   = new Vector3(12f, 4.8f, 20f),
                    lookOffset     = new Vector3(-4f, -0.8f, 0f),
                    minCamY = 12.0f, maxCamY = 22.8f
                },
                // ST-07 环锭细纱机
                new JourneySegment
                {
                    stationIndex = 6, isLogisticsLink = false,
                    phaseTag = "阶段 7/9 · 成纱核心工段",
                    title = "ST-07 高速环锭细纱机 · 万转钢丝圈加捻成细纱",
                    transformBadge = "粗纱管 → 环锭细纱管纱",
                    subtitle = "18000 r/min 锭子与钢丝圈拉出晶莹高速纱线气圈，完成全厂最关键的细纱牵伸加捻与集体落纱",
                    form = BatchMaterialForm.SpinningCop,
                    durationSec = 5.6f,
                    waypoints = new[]
                    {
                        new Vector3(-16.2f, 9.8f, 142.0f),
                        new Vector3(-16.2f, 5.4f, 132.0f),
                        new Vector3(-16.2f, 3.6f, 166.0f)
                    },
                    camOffsetStart = new Vector3(-19f, 6.8f, 10f),
                    camOffsetEnd   = new Vector3(-18f, 7.2f, 12f),
                    lookOffset     = new Vector3(0f, 0.5f, 0f),
                    minCamY = 6.5f, maxCamY = 21.5f
                },
                // 链路 7，管纱钉盘输送
                new JourneySegment
                {
                    stationIndex = 6, isLogisticsLink = true,
                    phaseTag = "物流段 Link 7 · 细络联钉盘托盘输送带",
                    title = "细络联钉盘输送线 · 细纱管纱排队直入络筒机",
                    transformBadge = "细纱管纱 → 钉盘托盘连线输送",
                    subtitle = "每支细纱管纱直立插装在圆形钉盘托盘上，沿不锈钢轨道平稳拐弯直达 ST-08 络筒机管库",
                    form = BatchMaterialForm.SpinningCop,
                    durationSec = 4.6f,
                    waypoints = new[]
                    {
                        new Vector3(-16.2f, 3.4f, 172.5f),
                        new Vector3(-16.2f, 3.4f, 206.0f),
                        new Vector3(-36.5f, 3.4f, 206.0f),
                        new Vector3(-36.5f, 3.4f, 229.6f)
                    },
                    camOffsetStart = new Vector3(-15f, 8.2f, 12f),
                    camOffsetEnd   = new Vector3(15f, 8.2f, -12f),
                    lookOffset     = new Vector3(0f, 0.3f, 0f),
                    minCamY = 6.5f, maxCamY = 21.0f
                },
                // ST-08 自动络筒机
                new JourneySegment
                {
                    stationIndex = 7, isLogisticsLink = false,
                    phaseTag = "阶段 8/9 · 成品卷装工段",
                    title = "ST-08 全自动络筒机 · 电清空气捻接卷绕大筒纱",
                    transformBadge = "细纱管纱 → 成品无结大筒纱",
                    subtitle = "光电清纱器切除微细纱疵并经空气捻接器无结接续，高速槽筒将多支管纱卷绕为大卷装成品筒纱",
                    form = BatchMaterialForm.YarnCone,
                    durationSec = 5.4f,
                    waypoints = new[]
                    {
                        new Vector3(-36.5f, 4.2f, 234.0f),
                        new Vector3(-36.5f, 5.8f, 244.0f),
                        new Vector3(-36.5f, 4.6f, 268.0f)
                    },
                    camOffsetStart = new Vector3(19f, 7.0f, -8f),
                    camOffsetEnd   = new Vector3(19f, 7.2f, 10f),
                    lookOffset     = new Vector3(0f, 0.6f, 0f),
                    minCamY = 6.5f, maxCamY = 21.5f
                },
                // 链路 8，AGV 沿玻璃连廊跨车间运输
                new JourneySegment
                {
                    stationIndex = 7, isLogisticsLink = true,
                    phaseTag = "物流段 Link 8 · 跨车间筒纱 AGV 与连廊坡道",
                    title = "跨车间 AGV 编队 · 攀登透明连廊直抵二号质检库",
                    transformBadge = "成品筒纱篮 → 跨车间连廊爬坡入库",
                    subtitle = "满载成品筒纱的 AGV 编队驶出 1 号纺纱车间，攀登全封闭玻璃爬坡连廊（+2.7m）直抵 2 号智能车间",
                    form = BatchMaterialForm.YarnCone,
                    durationSec = 6.8f,
                    waypoints = new[]
                    {
                        new Vector3(-21.0f, 2.8f, 288.6f),
                        new Vector3(54.8f, 2.8f, 288.6f),
                        new Vector3(54.8f, 2.8f, 315.8f),
                        new Vector3(50.6f, 5.5f, 346.2f),
                        new Vector3(50.6f, 5.5f, 353.0f),
                        new Vector3(39.5f, 5.5f, 353.0f),
                        new Vector3(39.5f, 5.5f, 360.5f)
                    },
                    camOffsetStart = new Vector3(-12f, 10.5f, -14f),
                    camOffsetEnd   = new Vector3(16f, 8.2f, -14f),
                    lookOffset     = new Vector3(0f, 0.6f, 4f),
                    minCamY = 8.0f, maxCamY = 16.0f
                },
                // ST-09 视觉检测、机械臂分拣与立体入库
                new JourneySegment
                {
                    stationIndex = 8, isLogisticsLink = false,
                    phaseTag = "阶段 9/9 · 终检与数字孪生入库",
                    title = "ST-09 AI 视觉终检 · 机械臂码垛入智能立体库",
                    transformBadge = "成品筒纱 → 360° AI 质检入库",
                    subtitle = "筒纱穿越蓝色线阵 AI 视觉隧道完成 360° 无损终检，由六轴机械臂码垛交堆垛机精准存入孪生高架库位",
                    form = BatchMaterialForm.PalletBox,
                    durationSec = 7.2f,
                    waypoints = new[]
                    {
                        new Vector3(39.5f, 5.5f, 364.0f),
                        new Vector3(39.5f, 5.6f, 386.0f),
                        new Vector3(36.4f, 6.8f, 397.6f),
                        new Vector3(39.5f, 7.8f, 412.0f),
                        new Vector3(39.5f, 9.6f, 428.0f),
                        new Vector3(32.0f, 10.6f, 428.0f)
                    },
                    camOffsetStart = new Vector3(-20f, 8.2f, -18f),
                    camOffsetEnd   = new Vector3(-22f, 5.2f, -20f),
                    lookOffset     = new Vector3(3f, 0.8f, 5f),
                    minCamY = 8.2f, maxCamY = 15.6f
                }
            };

            int n = _segments.Length;
            _segStartNorm = new float[n];
            _segEndNorm = new float[n];
            _totalDuration = 0f;
            for (int i = 0; i < n; i++) _totalDuration += _segments[i].durationSec;
            float acc = 0f;
            for (int i = 0; i < n; i++)
            {
                _segStartNorm[i] = acc / _totalDuration;
                acc += _segments[i].durationSec;
                _segEndNorm[i] = acc / _totalDuration;
            }
        }

        // 追踪模式的进入、退出与跳转
        public void StartJourney(float startNormalized = 0f, bool instantSnap = false)
        {
            ResolveFallbackRefs();
            if (_segments == null || _segments.Length == 0) BuildJourneySegments();

            // 先释放实训占用的相机与拾取控制权
            var singleHud = UnifiedSingleMachineHUD.Instance;
            if (singleHud != null && singleHud.IsActive)
                singleHud.ExitToFactory();

            EnsureTracerBuilt();
            EnsureHudBuilt();

            IsActive = true;
            IsPaused = false;
            _userYawOffset = 0f;
            _cameraInitialized = false;
            NormalizedProgress = Mathf.Clamp01(startNormalized);

            InteractionModeController.Activate(InteractionMode.Journey, -1, cameraRig, machineRaycaster, factoryHud);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_tracerRoot != null) _tracerRoot.SetActive(true);
            if (_hudRoot != null) _hudRoot.SetActive(true);

            EvaluateAndApply(NormalizedProgress, true);
            RefreshHudChrome();
            SimulationState.Instance?.PushLog("INFO", "启动全流程「一朵棉花的旅程」追踪模式 (BATCH-2026-001)");
        }

        public void StopJourney(bool restoreFactoryCamera = true)
        {
            if (!IsActive && (_hudRoot == null || !_hudRoot.activeSelf)) return;

            IsActive = false;
            ActiveStationIndex = -1;

            if (_tracerRoot != null) _tracerRoot.SetActive(false);
            if (_hudRoot != null) _hudRoot.SetActive(false);

            InteractionModeController.Activate(InteractionMode.Factory, -1, cameraRig, machineRaycaster, factoryHud);
            if (restoreFactoryCamera && cameraRig != null) cameraRig.ExitStationFocusToFactory();
        }

        public void JumpToStation(int stationIdx, bool instant = false)
        {
            if (_segments == null) BuildJourneySegments();
            int targetSeg = 0;
            for (int i = 0; i < _segments.Length; i++)
            {
                if (_segments[i].stationIndex == stationIdx && !_segments[i].isLogisticsLink)
                {
                    targetSeg = i;
                    break;
                }
            }
            NormalizedProgress = Mathf.Lerp(_segStartNorm[targetSeg], _segEndNorm[targetSeg], 0.18f);
            _userYawOffset = 0f;
            EvaluateAndApply(NormalizedProgress, instant);
            RefreshHudChrome();
        }

        /// <summary>按归一化进度直接定位，用于编辑器批量截取相同视角。</summary>
        public void EvaluateAtNormalizedForCapture(float normalizedProgress)
        {
            StartJourney(normalizedProgress, true);
            IsPaused = true;
            EvaluateAndApply(Mathf.Clamp01(normalizedProgress), true);
            RefreshHudChrome();
            Canvas.ForceUpdateCanvases();
        }

        private void Update()
        {
            if (!IsActive) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                StopJourney(true);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Space))
            {
                TogglePause();
            }

            // 允许按住右键调整跟拍偏航角
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!overUi && Input.GetMouseButton(1))
            {
                _userYawOffset += Input.GetAxis("Mouse X") * 2.8f;
            }

            if (!IsPaused)
            {
                float deltaNorm = (Time.deltaTime * PlaybackSpeed) / _totalDuration;
                NormalizedProgress += deltaNorm;
                if (NormalizedProgress >= 1f)
                    NormalizedProgress = 0f; // 到达终点后循环播放
            }

            EvaluateAndApply(NormalizedProgress, false);
            RefreshHudChrome();
        }

        private void EvaluateAndApply(float normT, bool snapCamera)
        {
            if (_segments == null || _segments.Length == 0) return;

            int segIdx = _segments.Length - 1;
            for (int i = 0; i < _segments.Length; i++)
            {
                if (normT <= _segEndNorm[i] || i == _segments.Length - 1)
                {
                    segIdx = i;
                    break;
                }
            }

            ActiveSegmentIndex = segIdx;
            var seg = _segments[segIdx];
            ActiveStationIndex = seg.stationIndex;
            SimulationState.Instance?.Interaction.Set(InteractionMode.Journey, ActiveStationIndex);

            float segSpan = Mathf.Max(0.0001f, _segEndNorm[segIdx] - _segStartNorm[segIdx]);
            float localU = Mathf.Clamp01((normT - _segStartNorm[segIdx]) / segSpan);

            Vector3 tracerPos = SamplePolyline(seg.waypoints, localU, out Vector3 tangent);

            // 沿轨迹移动批次标记
            if (_tracerRoot != null)
            {
                _tracerRoot.transform.position = tracerPos;
                if (tangent.sqrMagnitude > 0.001f)
                {
                    Quaternion yawRot = Quaternion.LookRotation(new Vector3(tangent.x, 0f, tangent.z).sqrMagnitude > 0.001f
                        ? new Vector3(tangent.x, 0f, tangent.z).normalized : Vector3.forward, Vector3.up);
                    if (_coreAnchor != null)
                        _coreAnchor.rotation = yawRot;
                }

                float tSpin = Application.isPlaying ? Time.time : (normT * 42f);
                if (_outerRingTf != null)
                    _outerRingTf.localRotation = Quaternion.Euler(0f, tSpin * 85f, 0f);
                if (_innerRingTf != null)
                    _innerRingTf.localRotation = Quaternion.Euler(26f, -tSpin * 135f, 18f);
                if (_beamTf != null)
                {
                    float pulse = 1.0f + 0.14f * Mathf.Sin(tSpin * 4.5f);
                    _beamTf.localScale = new Vector3(0.055f * pulse, 1.35f, 0.055f * pulse);
                }

                // 只激活当前物料形态
                BatchMaterialForm displayForm = seg.form;
                // 在仓储工位中途将筒纱切换为托盘箱
                if (segIdx == _segments.Length - 1 && localU < 0.42f)
                    displayForm = BatchMaterialForm.YarnCone;
                SetActiveFormMesh(displayForm);
            }

            // 限制跟拍高度，避免镜头穿过屋顶
            Vector3 desiredOffset = Vector3.Lerp(seg.camOffsetStart, seg.camOffsetEnd, localU);
            if (Mathf.Abs(_userYawOffset) > 0.01f)
                desiredOffset = Quaternion.Euler(0f, _userYawOffset, 0f) * desiredOffset;

            Vector3 desiredCamPos = tracerPos + desiredOffset;
            desiredCamPos.y = Mathf.Clamp(desiredCamPos.y, seg.minCamY, seg.maxCamY);
            Vector3 desiredLookAt = tracerPos + seg.lookOffset;

            if (snapCamera || !_cameraInitialized)
            {
                _curCamPos = desiredCamPos;
                _curLookAt = desiredLookAt;
                _cameraInitialized = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-3.4f * Time.unscaledDeltaTime);
                _curCamPos = Vector3.Lerp(_curCamPos, desiredCamPos, k);
                _curLookAt = Vector3.Lerp(_curLookAt, desiredLookAt, k);
            }

            if (targetCamera != null)
            {
                targetCamera.transform.position = _curCamPos;
                targetCamera.transform.LookAt(_curLookAt, Vector3.up);
            }
        }

        private static Vector3 SamplePolyline(Vector3[] pts, float u01, out Vector3 tangent)
        {
            tangent = Vector3.forward;
            if (pts == null || pts.Length == 0) return Vector3.zero;
            if (pts.Length == 1) return pts[0];

            float total = 0f;
            float[] cum = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++)
            {
                total += Vector3.Distance(pts[i - 1], pts[i]);
                cum[i] = total;
            }
            if (total < 0.001f) return pts[0];

            float d = Mathf.Clamp01(u01) * total;
            for (int i = 1; i < pts.Length; i++)
            {
                if (d <= cum[i] || i == pts.Length - 1)
                {
                    float seg = Mathf.Max(0.0001f, cum[i] - cum[i - 1]);
                    float t = Mathf.Clamp01((d - cum[i - 1]) / seg);
                    tangent = (pts[i] - pts[i - 1]).normalized;
                    return Vector3.Lerp(pts[i - 1], pts[i], t);
                }
            }
            return pts[pts.Length - 1];
        }

        // 动态生成批次标记
        private void EnsureTracerBuilt()
        {
            if (_tracerRoot != null) return;

            var existing = GameObject.Find("BatchTracer_BATCH2026001");
            if (existing != null) DestroyImmediate(existing);

            _tracerRoot = new GameObject("BatchTracer_BATCH2026001");

            Material cyanMat = matLaserCyan != null ? matLaserCyan : CreateFallbackMat(new Color(0.18f, 0.85f, 1f), true);
            Material cottonMat = matCottonFleece != null ? matCottonFleece : CreateFallbackMat(new Color(0.96f, 0.96f, 0.94f), false);
            Material creamMat = matRovingCream != null ? matRovingCream : CreateFallbackMat(new Color(0.97f, 0.94f, 0.83f), false);
            Material baleMat = matBaleWrap != null ? matBaleWrap : CreateFallbackMat(new Color(0.86f, 0.80f, 0.68f), false);
            Material canMat = matSliverCan != null ? matSliverCan : CreateFallbackMat(new Color(0.74f, 0.82f, 0.88f), false);
            Material tealMat = matAccentTeal != null ? matAccentTeal : CreateFallbackMat(new Color(0.08f, 0.56f, 0.68f), false);
            Material yellowMat = matSafetyYellow != null ? matSafetyYellow : CreateFallbackMat(new Color(0.95f, 0.74f, 0.16f), false);

            // 内外旋转光环
            Mesh torusOuter = BuildTorusMesh(1.95f, 0.085f, 40, 12);
            Mesh torusInner = BuildTorusMesh(1.38f, 0.065f, 36, 10);

            var outerGo = new GameObject("HoloRing_Outer");
            outerGo.transform.SetParent(_tracerRoot.transform, false);
            outerGo.AddComponent<MeshFilter>().sharedMesh = torusOuter;
            outerGo.AddComponent<MeshRenderer>().sharedMaterial = cyanMat;
            _outerRingTf = outerGo.transform;

            var innerGo = new GameObject("HoloRing_Inner");
            innerGo.transform.SetParent(_tracerRoot.transform, false);
            innerGo.AddComponent<MeshFilter>().sharedMesh = torusInner;
            innerGo.AddComponent<MeshRenderer>().sharedMaterial = cyanMat;
            _innerRingTf = innerGo.transform;

            // 定位指针与菱形标记
            var beamGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beamGo.name = "HoloBeacon_Spire";
            DestroyImmediate(beamGo.GetComponent<Collider>());
            beamGo.transform.SetParent(_tracerRoot.transform, false);
            beamGo.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            beamGo.transform.localScale = new Vector3(0.055f, 1.35f, 0.055f);
            beamGo.GetComponent<Renderer>().sharedMaterial = cyanMat;
            _beamTf = beamGo.transform;

            var tipGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tipGo.name = "HoloBeacon_Diamond";
            DestroyImmediate(tipGo.GetComponent<Collider>());
            tipGo.transform.SetParent(_tracerRoot.transform, false);
            tipGo.transform.localPosition = new Vector3(0f, 3.45f, 0f);
            tipGo.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            tipGo.transform.localScale = Vector3.one * 0.34f;
            tipGo.GetComponent<Renderer>().sharedMaterial = cyanMat;

            // 低强度青色点光源
            var lightGo = new GameObject("HoloPointLight");
            lightGo.transform.SetParent(_tracerRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            _tracerLight = lightGo.AddComponent<Light>();
            _tracerLight.type = LightType.Point;
            _tracerLight.color = new Color(0.24f, 0.85f, 1.0f);
            _tracerLight.range = 11.5f;
            _tracerLight.intensity = 2.4f;

            // 容纳不同形态的物料模型
            var coreGo = new GameObject("MorphingCottonCore");
            coreGo.transform.SetParent(_tracerRoot.transform, false);
            _coreAnchor = coreGo.transform;

            _formMeshes = new GameObject[7];
            _formMeshes[(int)BatchMaterialForm.CottonBale] = BuildBaleForm(_coreAnchor, baleMat, cottonMat, yellowMat);
            _formMeshes[(int)BatchMaterialForm.FlyingFlock] = BuildFlockForm(_coreAnchor, cottonMat);
            _formMeshes[(int)BatchMaterialForm.SliverCan] = BuildSliverCanForm(_coreAnchor, canMat, cottonMat, tealMat);
            _formMeshes[(int)BatchMaterialForm.RovingBobbin] = BuildRovingBobbinForm(_coreAnchor, creamMat, tealMat);
            _formMeshes[(int)BatchMaterialForm.SpinningCop] = BuildSpinningCopForm(_coreAnchor, creamMat, yellowMat);
            _formMeshes[(int)BatchMaterialForm.YarnCone] = BuildYarnConeForm(_coreAnchor, creamMat, tealMat);
            _formMeshes[(int)BatchMaterialForm.PalletBox] = BuildPalletBoxForm(_coreAnchor, cottonMat, tealMat, yellowMat);

            _currentForm = (BatchMaterialForm)(-1);
            SetActiveFormMesh(BatchMaterialForm.CottonBale);
        }

        private void SetActiveFormMesh(BatchMaterialForm form)
        {
            if (_formMeshes == null || _currentForm == form) return;
            _currentForm = form;
            for (int i = 0; i < _formMeshes.Length; i++)
            {
                if (_formMeshes[i] != null)
                    _formMeshes[i].SetActive(i == (int)form);
            }
        }

        private static GameObject AddPrim(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject BuildBaleForm(Transform p, Material baleMat, Material cottonMat, Material strapMat)
        {
            var root = new GameObject("Form_CottonBale");
            root.transform.SetParent(p, false);
            AddPrim(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(1.18f, 0.82f, 0.90f), baleMat);
            AddPrim(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.44f, 0f), new Vector3(1.06f, 0.14f, 0.80f), cottonMat);
            AddPrim(root.transform, PrimitiveType.Cube, new Vector3(-0.34f, 0f, 0f), new Vector3(0.05f, 0.86f, 0.94f), strapMat);
            AddPrim(root.transform, PrimitiveType.Cube, new Vector3(0.34f, 0f, 0f), new Vector3(0.05f, 0.86f, 0.94f), strapMat);
            return root;
        }

        private static GameObject BuildFlockForm(Transform p, Material cottonMat)
        {
            var root = new GameObject("Form_FlyingFlock");
            root.transform.SetParent(p, false);
            AddPrim(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.05f, 0f), new Vector3(0.95f, 0.78f, 0.88f), cottonMat);
            AddPrim(root.transform, PrimitiveType.Sphere, new Vector3(0.36f, 0.24f, 0.22f), new Vector3(0.68f, 0.56f, 0.62f), cottonMat);
            AddPrim(root.transform, PrimitiveType.Sphere, new Vector3(-0.34f, -0.14f, -0.20f), new Vector3(0.64f, 0.54f, 0.58f), cottonMat);
            return root;
        }

        private static GameObject BuildSliverCanForm(Transform p, Material canMat, Material cottonMat, Material rimMat)
        {
            var root = new GameObject("Form_SliverCan");
            root.transform.SetParent(p, false);
            AddPrim(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.86f, 0.72f, 0.86f), canMat);
            AddPrim(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.68f, 0f), new Vector3(0.90f, 0.06f, 0.90f), rimMat);
            AddPrim(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0f), new Vector3(0.76f, 0.28f, 0.76f), cottonMat);
            return root;
        }

        private static GameObject BuildRovingBobbinForm(Transform p, Material creamMat, Material coreMat)
        {
            var root = new GameObject("Form_RovingBobbin");
            root.transform.SetParent(p, false);
            AddPrim(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.56f, 0.74f, 0.56f), creamMat);
            AddPrim(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.22f, 0.96f, 0.22f), coreMat);
            AddPrim(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.72f, 0f), new Vector3(0.46f, 0.06f, 0.46f), coreMat);
            AddPrim(root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.72f, 0f), new Vector3(0.46f, 0.06f, 0.46f), coreMat);
            return root;
        }

        private static GameObject BuildSpinningCopForm(Transform p, Material creamMat, Material tipMat)
        {
            var root = new GameObject("Form_SpinningCop");
            root.transform.SetParent(p, false);
            AddPrim(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.32f, 0.72f, 0.32f), creamMat);
            AddPrim(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.66f, 0f), new Vector3(0.18f, 0.16f, 0.18f), tipMat);
            AddPrim(root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.72f, 0f), new Vector3(0.60f, 0.08f, 0.60f), tipMat);
            return root;
        }

        private static GameObject BuildYarnConeForm(Transform p, Material creamMat, Material coreMat)
        {
            var root = new GameObject("Form_YarnCone");
            root.transform.SetParent(p, false);
            AddPrim(root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.15f, 0f), new Vector3(0.86f, 0.44f, 0.86f), creamMat);
            AddPrim(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.64f, 0.34f, 0.64f), creamMat);
            AddPrim(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.62f, 0f), new Vector3(0.32f, 0.14f, 0.32f), coreMat);
            return root;
        }

        private static GameObject BuildPalletBoxForm(Transform p, Material cottonMat, Material tealMat, Material yellowMat)
        {
            var root = new GameObject("Form_PalletBox");
            root.transform.SetParent(p, false);
            AddPrim(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.44f, 0f), new Vector3(1.25f, 0.14f, 1.05f), tealMat);
            AddPrim(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(1.12f, 0.88f, 0.92f), cottonMat);
            AddPrim(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0.47f), new Vector3(0.62f, 0.24f, 0.04f), yellowMat);
            return root;
        }

        private static Mesh BuildTorusMesh(float majorR, float minorR, int majSeg, int minSeg)
        {
            var verts = new Vector3[majSeg * minSeg];
            var norms = new Vector3[verts.Length];
            var tris = new int[majSeg * minSeg * 6];

            for (int i = 0; i < majSeg; i++)
            {
                float u = (i / (float)majSeg) * Mathf.PI * 2f;
                float cu = Mathf.Cos(u), su = Mathf.Sin(u);
                for (int j = 0; j < minSeg; j++)
                {
                    float v = (j / (float)minSeg) * Mathf.PI * 2f;
                    float cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                    int idx = i * minSeg + j;
                    float r = majorR + minorR * cv;
                    verts[idx] = new Vector3(r * cu, minorR * sv, r * su);
                    norms[idx] = new Vector3(cv * cu, sv, cv * su).normalized;
                }
            }

            int ti = 0;
            for (int i = 0; i < majSeg; i++)
            {
                int ni = (i + 1) % majSeg;
                for (int j = 0; j < minSeg; j++)
                {
                    int nj = (j + 1) % minSeg;
                    int a = i * minSeg + j;
                    int b = ni * minSeg + j;
                    int c = ni * minSeg + nj;
                    int d = i * minSeg + nj;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                }
            }

            var mesh = new Mesh { name = "HoloTorusMesh" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material CreateFallbackMat(Color col, bool emissive)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (emissive && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", col * 2.2f);
            }
            return m;
        }

        // 构建批次追踪界面
        private void EnsureHudBuilt()
        {
            if (_uiBuilt && _hudRoot != null) return;

            var old = GameObject.Find("BatchJourneyHUD_Canvas");
            if (old != null) DestroyImmediate(old);

            if (uiFont != null && uiFont.material != null && _crispRegMat == null)
            {
                _crispRegMat = new Material(uiFont.material);
                if (_crispRegMat.HasProperty("_FaceDilate")) _crispRegMat.SetFloat("_FaceDilate", -0.02f);
                if (_crispRegMat.HasProperty("_Sharpness")) _crispRegMat.SetFloat("_Sharpness", 0.42f);
                if (_crispRegMat.HasProperty("_OutlineWidth")) _crispRegMat.SetFloat("_OutlineWidth", 0f);
            }
            if (uiFontBold != null && uiFontBold.material != null && _crispBoldMat == null)
            {
                _crispBoldMat = new Material(uiFontBold.material);
                if (_crispBoldMat.HasProperty("_FaceDilate")) _crispBoldMat.SetFloat("_FaceDilate", -0.03f);
                if (_crispBoldMat.HasProperty("_Sharpness")) _crispBoldMat.SetFloat("_Sharpness", 0.45f);
                if (_crispBoldMat.HasProperty("_OutlineWidth")) _crispBoldMat.SetFloat("_OutlineWidth", 0f);
            }

            var canvasGo = new GameObject("BatchJourneyHUD_Canvas");
            _hudCanvas = canvasGo.AddComponent<Canvas>();
            _hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _hudCanvas.sortingOrder = 55;
            _hudCanvas.pixelPerfect = true;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _hudRoot = new GameObject("JourneyHudRoot");
            var rootRt = _hudRoot.AddComponent<RectTransform>();
            rootRt.SetParent(canvasGo.transform, false);
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 左上角批次信息
            var topLeft = CreateGlassPanel(_hudRoot.transform, "TopLeftPill",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -22f), new Vector2(648f, 48f), spPillGlass, ColGlassBg);

            var tlLayout = topLeft.AddComponent<HorizontalLayoutGroup>();
            tlLayout.padding = new RectOffset(18, 18, 6, 6);
            tlLayout.spacing = 12;
            tlLayout.childAlignment = TextAnchor.MiddleLeft;
            tlLayout.childControlWidth = false;
            tlLayout.childControlHeight = true;

            var batchTxt = CreateLabel(topLeft.transform, "BATCH-2026-001 · 一朵棉花的旅程", 17f, true, ColWhite);
            batchTxt.rectTransform.sizeDelta = new Vector2(280f, 34f);

            var sep = CreateLabel(topLeft.transform, "|", 16f, false, new Color(1f, 1f, 1f, 0.28f));
            sep.rectTransform.sizeDelta = new Vector2(10f, 34f);
            sep.alignment = TextAlignmentOptions.Center;

            _topPhaseBadge = CreateLabel(topLeft.transform, "阶段 1/9 · 加工工段", 15f, true, ColSky);
            _topPhaseBadge.rectTransform.sizeDelta = new Vector2(308f, 34f);

            // 右上角播放控制
            var topRight = CreateGlassPanel(_hudRoot.transform, "TopRightDock",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-26f, -22f), new Vector2(316f, 48f), spPillGlass, ColGlassBg);

            var trLayout = topRight.AddComponent<HorizontalLayoutGroup>();
            trLayout.padding = new RectOffset(8, 8, 6, 6);
            trLayout.spacing = 8;
            trLayout.childAlignment = TextAnchor.MiddleCenter;
            trLayout.childControlWidth = false;
            trLayout.childControlHeight = true;

            var btnPause = CreatePillButton(topRight.transform, "暂停", 82f, 34f, spPillIdle, ColIdleBtn, ColWhite, out _btnPauseText);
            btnPause.onClick.AddListener(TogglePause);

            var btnSpeed = CreatePillButton(topRight.transform, "1x", 64f, 34f, spPillIdle, ColIdleBtn, ColSky, out _btnSpeedText);
            btnSpeed.onClick.AddListener(CycleSpeed);

            var btnExit = CreatePillButton(topRight.transform, "← 返回全厂", 132f, 34f, spPillActiveSky, ColSky, ColWhite, out _);
            btnExit.onClick.AddListener(() => StopJourney(true));

            // 底部居中面板，留出设备观察区域
            var botDock = CreateGlassPanel(_hudRoot.transform, "BottomCinemaDock",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(1380f, 134f), spCardGlass, ColGlassBg);

            // 首行显示标题、物料形态与进度
            var row1 = new GameObject("Row1_Header");
            var r1Rt = row1.AddComponent<RectTransform>();
            r1Rt.SetParent(botDock.transform, false);
            r1Rt.anchorMin = new Vector2(0f, 1f);
            r1Rt.anchorMax = new Vector2(1f, 1f);
            r1Rt.pivot = new Vector2(0.5f, 1f);
            r1Rt.anchoredPosition = new Vector2(0f, -12f);
            r1Rt.sizeDelta = new Vector2(-44f, 30f);

            _botTitleText = CreateLabel(row1.transform, "ST-01 往复抓棉机 · 逐层开松混棉", 20f, true, ColWhite);
            _botTitleText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _botTitleText.rectTransform.anchorMax = new Vector2(0.56f, 1f);
            _botTitleText.rectTransform.offsetMin = Vector2.zero;
            _botTitleText.rectTransform.offsetMax = Vector2.zero;
            _botTitleText.overflowMode = TextOverflowModes.Ellipsis;

            // 物料变化标签
            var badgeGo = CreateGlassPanel(row1.transform, "TransformBadge",
                new Vector2(0.57f, 0.5f), new Vector2(0.57f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(360f, 28f), spPillIdle, new Color(0.11f, 0.25f, 0.36f, 0.92f));
            _botTransformBadge = CreateLabel(badgeGo.transform, "原棉包 → 细小棉束", 15f, true, ColMint);
            _botTransformBadge.alignment = TextAlignmentOptions.Center;
            _botTransformBadge.rectTransform.anchorMin = Vector2.zero;
            _botTransformBadge.rectTransform.anchorMax = Vector2.one;
            _botTransformBadge.rectTransform.offsetMin = Vector2.zero;
            _botTransformBadge.rectTransform.offsetMax = Vector2.zero;

            _botProgressPctText = CreateLabel(row1.transform, "全线进度 0%", 15f, true, ColSky);
            _botProgressPctText.alignment = TextAlignmentOptions.MidlineRight;
            _botProgressPctText.rectTransform.anchorMin = new Vector2(0.84f, 0f);
            _botProgressPctText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _botProgressPctText.rectTransform.offsetMin = Vector2.zero;
            _botProgressPctText.rectTransform.offsetMax = Vector2.zero;

            // 第二行显示说明
            _botSubtitleText = CreateLabel(botDock.transform, "当前物流载体与工艺说明", 14.5f, false, ColSub);
            _botSubtitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _botSubtitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _botSubtitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _botSubtitleText.rectTransform.anchoredPosition = new Vector2(0f, -45f);
            _botSubtitleText.rectTransform.sizeDelta = new Vector2(-44f, 22f);
            _botSubtitleText.overflowMode = TextOverflowModes.Ellipsis;

            // 第三行显示进度条
            var trackGo = new GameObject("ProgressTrack");
            var trackRt = trackGo.AddComponent<RectTransform>();
            trackRt.SetParent(botDock.transform, false);
            trackRt.anchorMin = new Vector2(0f, 1f);
            trackRt.anchorMax = new Vector2(1f, 1f);
            trackRt.pivot = new Vector2(0.5f, 1f);
            trackRt.anchoredPosition = new Vector2(0f, -72f);
            trackRt.sizeDelta = new Vector2(-44f, 8f);
            var trackImg = trackGo.AddComponent<UIImage>();
            trackImg.sprite = spBarPill;
            trackImg.type = UIImage.Type.Sliced;
            trackImg.color = new Color(1f, 1f, 1f, 0.14f);

            var fillGo = new GameObject("ProgressFill");
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.SetParent(trackGo.transform, false);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0.1f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            _botProgressFill = fillGo.AddComponent<UIImage>();
            _botProgressFill.sprite = spBarPill;
            _botProgressFill.type = UIImage.Type.Sliced;
            _botProgressFill.color = ColSky;

            // 第四行支持九工位跳转
            var chipBar = new GameObject("StationJumpBar");
            var chipRt = chipBar.AddComponent<RectTransform>();
            chipRt.SetParent(botDock.transform, false);
            chipRt.anchorMin = new Vector2(0f, 0f);
            chipRt.anchorMax = new Vector2(1f, 0f);
            chipRt.pivot = new Vector2(0.5f, 0f);
            chipRt.anchoredPosition = new Vector2(0f, 12f);
            chipRt.sizeDelta = new Vector2(-44f, 34f);

            var chipLayout = chipBar.AddComponent<HorizontalLayoutGroup>();
            chipLayout.spacing = 8f;
            chipLayout.childAlignment = TextAnchor.MiddleCenter;
            chipLayout.childControlWidth = true;
            chipLayout.childControlHeight = true;
            chipLayout.childForceExpandWidth = true;
            chipLayout.childForceExpandHeight = true;

            _stationJumpBtns = new Button[9];
            _stationJumpTxts = new TextMeshProUGUI[9];
            for (int i = 0; i < 9; i++)
            {
                int idx = i;
                var btn = CreatePillButton(chipBar.transform, StationChipLabels[i], 120f, 32f, spPillIdle, ColIdleBtn, ColSub, out var txt);
                btn.onClick.AddListener(() => JumpToStation(idx, false));
                _stationJumpBtns[i] = btn;
                _stationJumpTxts[i] = txt;
            }

            _uiBuilt = true;
        }

        private void RefreshHudChrome()
        {
            if (!_uiBuilt || _segments == null || ActiveSegmentIndex < 0 || ActiveSegmentIndex >= _segments.Length)
                return;

            var seg = _segments[ActiveSegmentIndex];
            if (_topPhaseBadge != null) _topPhaseBadge.text = seg.phaseTag;
            if (_btnPauseText != null) _btnPauseText.text = IsPaused ? "继续" : "暂停";
            if (_btnSpeedText != null) _btnSpeedText.text = $"{PlaybackSpeed:0.#}x";
            if (_botTitleText != null) _botTitleText.text = seg.title;
            if (_botTransformBadge != null) _botTransformBadge.text = seg.transformBadge;
            if (_botSubtitleText != null) _botSubtitleText.text = seg.subtitle;
            if (_botProgressPctText != null) _botProgressPctText.text = $"全线进度 {Mathf.RoundToInt(NormalizedProgress * 100f)}%";

            if (_botProgressFill != null)
            {
                var rt = _botProgressFill.rectTransform;
                rt.anchorMax = new Vector2(Mathf.Clamp(NormalizedProgress, 0.015f, 1f), 1f);
            }

            for (int i = 0; i < 9; i++)
            {
                if (_stationJumpBtns == null || _stationJumpBtns[i] == null) continue;
                var img = _stationJumpBtns[i].GetComponent<UIImage>();
                bool isCurrent = (i == seg.stationIndex);
                bool isPast = (i < seg.stationIndex);
                if (img != null)
                {
                    Sprite sp = isCurrent ? spPillActiveSky : (isPast ? spPillActiveWhite : spPillIdle);
                    if (sp != null) { img.sprite = sp; img.type = UIImage.Type.Sliced; img.color = Color.white; }
                    else { img.sprite = null; img.color = isCurrent ? ColSky : (isPast ? new Color(0.86f, 0.93f, 0.99f, 0.92f) : ColIdleBtn); }
                }
                if (_stationJumpTxts[i] != null)
                    _stationJumpTxts[i].color = isPast ? ColDark : (isCurrent ? ColWhite : ColSub);
            }
        }

        private void TogglePause()
        {
            IsPaused = !IsPaused;
            RefreshHudChrome();
        }

        private void CycleSpeed()
        {
            _speedIdx = (_speedIdx + 1) % _speeds.Length;
            RefreshHudChrome();
        }

        private GameObject CreateGlassPanel(Transform parent, string name,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Sprite sprite, Color fallbackColor)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<UIImage>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = UIImage.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor;
            }
            return go;
        }

        private Button CreatePillButton(Transform parent, string label, float w, float h, Sprite sprite, Color fallbackBg, Color fg, out TextMeshProUGUI txt)
        {
            var go = new GameObject("Btn_" + label);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(w, h);
            var img = go.AddComponent<UIImage>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = UIImage.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackBg;
            }
            var btn = go.AddComponent<Button>();
            IndustrialUITheme.ButtonFeedback(btn);
            btn.targetGraphic = img;

            txt = CreateLabel(go.transform, label, 14.5f, true, fg);
            txt.alignment = TextAlignmentOptions.Center;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        private TextMeshProUGUI CreateLabel(Transform parent, string text, float size, bool bold, Color col)
        {
            var go = new GameObject("Txt");
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = col;
            tmp.fontStyle = FontStyles.Normal;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.enableWordWrapping = false;
            if (bold && uiFontBold != null)
            {
                tmp.font = uiFontBold;
                if (_crispBoldMat != null) tmp.fontMaterial = _crispBoldMat;
            }
            else if (uiFont != null)
            {
                tmp.font = uiFont;
                if (_crispRegMat != null) tmp.fontMaterial = _crispRegMat;
            }
            return tmp;
        }
    }
}
