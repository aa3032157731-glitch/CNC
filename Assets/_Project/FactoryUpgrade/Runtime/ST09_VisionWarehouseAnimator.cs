using CNC.DigitalTwin;
using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>仓储工位的视觉检测、机械臂分拣和堆垛机演示，接收跨车间运输的筒纱。</summary>
    public partial class ST09_VisionWarehouseAnimator : FactoryMachineUnitBase, IMaterialBatchConsumer
    {
        [Header("AI Vision Tunnel & Conveyor")]
        public Transform[] conveyorCones;
        public Renderer visionScanHaloRenderer;
        public Transform visionLaserCurtain;

        [Header("Articulated 6-Axis Robot Arm")]
        public Transform robotJ1Turret;
        public Transform robotJ2Shoulder;
        public Transform robotJ3Elbow;
        public Transform robotJ5Wrist;
        public Transform gripperLeft, gripperRight;
        public Transform stagingPallet, emptyPalletSupply;

        [Header("3-Axis Rail-Guided AS/RS Stacker Crane")]
        public Transform craneMastTravelZ;
        public Transform craneLiftCarriageY;
        public Transform craneShuttleForkX;
        public Transform forkSlideA, forkSlideB;
        public Transform shippingGate;

        [Header("16-Slot Digital Twin Warehouse Matrix (1:1 Synced with SimulationState)")]
        public GameObject[] warehouseSlotPallets;      // 对应 16 个货位
        public Renderer[] warehouseSlotLedIndicators;  // 对应 16 个货位

        [Header("3D Fault Visuals")]
        public GameObject faultVisionDust;
        public GameObject faultRobotGripJam;
        public GameObject faultCraneOverload;

        [Header("Process Telemetry")]
        public float inspectRatePerHr = 1800f;
        public float visionPassRatePct = 97.8f;
        public int occupiedSlots = 11;

        private bool _faultDustActive;
        private bool _faultRobotJamActive;
        private bool _faultCraneActive;
        private MaterialPropertyBlock _ledMpb;
        private static MachineTrainingProfile _cachedProfile;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color ColMint = new Color(0.22f, 0.88f, 0.62f, 1f);
        private static readonly Color ColAmber = new Color(0.99f, 0.76f, 0.22f, 1f);
        private static readonly Color ColDanger = new Color(0.98f, 0.42f, 0.42f, 1f);

        public override int StationIndex => 8;
        public override MachineTrainingProfile Profile => _cachedProfile ?? (_cachedProfile = BuildProfile());
        public override bool SupportsDoffAction => true;
        public override string DoffButtonLabel => "执行入库循环";

        public Vector3 GetAgvInfeedDockWorldPos() => transform.TransformPoint(new Vector3(0f, 0f, -10.5f));

        public float InputSupplyLevel => Mathf.Clamp01(_belt.Count / 6f);
        public Vector3 GetInputTransferWorldPos() => GetAgvInfeedDockWorldPos();

        // 旧链路的到货通知不能改变库存。实物必须经过 TryFeedCone。
        public void ReceiveReplenishedBatch() { }

        public void ApplyAllImmediate(float phase = 0.28f)
        {
            if (!Application.isPlaying)
            {
                PoseTool(Pick + Vector3.up * Lift, false);
                SetCrane(DockZ, DockY, 0f, -ForkSeat);
            }
            SyncWarehouseSlotsFromSim(true);
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public void SyncWarehouseSlotsFromSim(bool force)
        {
            if (warehouseSlotPallets == null || warehouseSlotPallets.Length == 0) return;
            if (_ledMpb == null) _ledMpb = new MaterialPropertyBlock();
            int occ = 0;
            for (int i = 0; i < warehouseSlotPallets.Length; i++)
            {
                bool filled = warehouseSlotPallets[i] != null;
                if (filled) occ++;
                if (warehouseSlotLedIndicators != null && i < warehouseSlotLedIndicators.Length && warehouseSlotLedIndicators[i] != null)
                {
                    Color col = filled ? new Color(0.18f, 0.85f, 1.0f, 1f) : new Color(0.16f, 0.22f, 0.28f, 1f);
                    Color em = filled ? new Color(0.25f, 1.8f, 2.4f, 1f) : Color.black;
                    if (_faultCraneActive && i == 5) { col = ColDanger; em = new Color(3.2f, 0.35f, 0.25f, 1f); }
                    _ledMpb.SetColor(BaseColorId, col);
                    _ledMpb.SetColor(EmissionColorId, em);
                    warehouseSlotLedIndicators[i].SetPropertyBlock(_ledMpb);
                }
            }
            occupiedSlots = occ;
            if (Application.isPlaying && SimulationState.Instance != null)
                SimulationState.Instance.PublishWarehouse(warehouseSlotPallets);
        }

        private void UpdateFaultObjects()
        {
            if (faultVisionDust != null) faultVisionDust.SetActive(_faultDustActive);
            if (faultRobotGripJam != null) faultRobotGripJam.SetActive(_faultRobotJamActive);
            if (faultCraneOverload != null) faultCraneOverload.SetActive(_faultCraneActive);
        }

        public override void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved)
        {
            if (resolved)
            {
                ClearAllFaultVisuals();
                return;
            }

            _faultDustActive = false;
            _faultRobotJamActive = false;
            _faultCraneActive = false;
            inspectRatePerHr = 1800f;
            visionPassRatePct = 97.8f;

            if (scenarioIdx == 0) // 工况 A，镜头积尘误判
            {
                _faultBlockingOutput = escalatedToRed && sopStep < 2;
                visionPassRatePct = sopStep < 2 ? (escalatedToRed ? 84.2f : 92.5f) : 97.8f;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.35f : 0.78f;
                    _faultDustActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultDustActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultDustActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.60f; _faultDustActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else if (scenarioIdx == 1) // 工况 B，机械臂抓偏急停
            {
                _faultBlockingOutput = sopStep < 2;
                _faultRobotJamActive = sopStep < 2;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.15f : 0.60f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultRobotJamActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.55f; _faultRobotJamActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else // 工况 C，货位超载卡位，先巡检
            {
                _faultCraneActive = sopStep < 3;
                _faultBlockingOutput = escalatedToRed && sopStep < 3;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.15f : 0.75f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "asrs_stacker_crane", "smart_rack_matrix" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultCraneActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }

            SyncWarehouseSlotsFromSim(true);
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void ClearAllFaultVisuals()
        {
            base.ClearAllFaultVisuals();
            _faultDustActive = false;
            _faultRobotJamActive = false;
            _faultCraneActive = false;
            isRunning = true;
            speedScale = 1.0f;
            inspectRatePerHr = 1800f;
            visionPassRatePct = 97.8f;
            SetFocusedParts(null);
            SyncWarehouseSlotsFromSim(true);
            UpdateFaultObjects();
        }

        public override void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2)
        {
            c0 = !isRunning ? "产线 已锁停" : $"节拍 {inspectRatePerHr:F0}/h";
            col0 = !isRunning ? ColAmber : ColMint;

            bool badPass = visionPassRatePct < 95f;
            c1 = badPass ? $"良率 {visionPassRatePct:F1}%!" : $"良率 {visionPassRatePct:F1}%";
            col1 = badPass ? ColDanger : ColMint;

            bool fullRack = _faultCraneActive || occupiedSlots >= 15;
            c2 = _faultCraneActive ? "演练 · 货位超载" : fullRack ? $"货位 {occupiedSlots}/16!" : $"货位 {occupiedSlots}/16";
            col2 = fullRack ? (escalatedToRed ? ColDanger : ColAmber) : ColMint;
        }

        private static MachineTrainingProfile BuildProfile()
        {
            return new MachineTrainingProfile
            {
                stationIndex = 8,
                deviceName = "视觉检测与立体库",
                toolsTitle = "检测立体库视角与剖视工具",
                overviewPivot = new Vector3(-0.15f, 1.45f, 0.85f),
                overviewYaw = 216f,
                overviewPitch = 13f,
                overviewDist = 8.4f,
                structureStages = new[]
                {
                    new MachineStructureStage
                    {
                        shortName = "01 AGV上料线", title = "01 · 跨车间 AGV 卸料与定位输送线",
                        oneLine = "承接 Link 8 跨车间 AGV 运抵的成品大筒子纱，经双侧导向滚筒自动居中送入 AI 视觉隧道。",
                        inputMat = "AGV 成品筒子筐", action = "自动接驳 · 居中定距", outputMat = "单列待检大筒子纱",
                        summary = "二号车间入口上料站实现与主车间络筒工段的无缝对接，自动识别批次条码并推送至质检工位。",
                        factorySafety = "• AGV 接驳对接区严禁人员站立或穿越\n• 严禁在运转中的滚筒输送线上用手拨正歪倒纱筒\n• 定期清理光电对射定位传感器灰尘",
                        partIds = new[] { "infeed_conveyor" },
                        pivot = new Vector3(0f, 0.95f, -6.4f), yaw = 152f, pitch = 12f, dist = 4.8f
                    },
                    new MachineStructureStage
                    {
                        shortName = "02 AI视觉隧道", title = "02 · 半剖透明 AI 视觉质检扫描隧道",
                        oneLine = "4 组高帧率工业相机配合蓝青频闪环光，360° 在线筛查大筒子成形塌边、油污与色差。",
                        inputMat = "单列待检大筒子纱", action = "深度学习视觉 · 毫秒判级", outputMat = "合格/不良分流指令",
                        summary = "检出准确率 ≥99.6%，检测数据实时回写 MES/数字孪生大屏良率看板，实现每只筒纱质量建档。",
                        factorySafety = "• 严禁直视强频闪补光环或带电伸手擦拭隧道内镜头\n• 清洁工业镜头须停机使用专用无尘镜布\n• 严禁遮挡隧道防尘帘导致环境光干扰误判",
                        partIds = new[] { "ai_vision_tunnel" },
                        pivot = new Vector3(0f, 1.25f, -3.2f), yaw = 155f, pitch = 11f, dist = 4.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "03 六轴机械臂", title = "03 · 真关节六轴分拣码垛工业机械臂",
                        oneLine = "高精度六轴工业机械臂依 AI 判级结果，将合格大筒码入托盘、不良品精准剔除至红槽。",
                        inputMat = "已判级大筒子纱", action = "六轴伺服抓取 · 智能分流", outputMat = "标准成品托盘 / 剔除件",
                        summary = "六轴伺服联动与气动柔性夹爪确保 1800 筒/小时高节拍码垛零碰伤，并与大屏良率统计实时同步。",
                        factorySafety = "• 最高红线：六轴机械臂高速摆动半径大、冲击力极强，严禁运转中越过安全围栏进入作业区\n• 排障或复位夹爪必须拍下急停并挂牌上锁\n• 定期复核气动夹爪气压防止掉筒",
                        partIds = new[] { "robot_arm_sorter" },
                        pivot = new Vector3(-0.60f, 1.28f, -0.45f), yaw = 154f, pitch = 12f, dist = 4.4f
                    },
                    new MachineStructureStage
                    {
                        shortName = "04 有轨堆垛机", title = "04 · 三轴伺服有轨巷道堆垛机",
                        oneLine = "沿巷道地轨与天轨高速平稳运行，X/Y/Z 三轴联动将成品托盘精准推入指定高层货位。",
                        inputMat = "码垛完成成品托盘", action = "三轴伺服定位 · 自动存取", outputMat = "精准入库托盘",
                        summary = "激光测距防撞与货叉伸缩联锁，实现黑灯无人化高频出入库，彻底替代人工高位叉车作业。",
                        factorySafety = "• 最高红线：堆垛机巷道为绝对无人禁入区，严禁运行中踏入地轨\n• 货叉伸缩卡位必须切断巷道总电并挂牌后再处置\n• 定期校核激光认址反光板",
                        partIds = new[] { "asrs_stacker_crane" },
                        pivot = new Vector3(0f, 1.65f, 4.8f), yaw = 166f, pitch = 9f, dist = 6.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "05 16货位矩阵", title = "05 · 16 货位数字孪生自动化立体货架",
                        oneLine = "高层双排货架配备 16 组带发光指示灯的示范货位，与主界面 4×4 货位矩阵 1:1 实时映射。",
                        inputMat = "WMS 货位分配指令", action = "数字孪生映射 · 智能仓储", outputMat = "可追溯成品库存",
                        summary = "每只托盘均绑定棉包批次、梳棉/络筒机台号与视觉质检结果，形成从 ST-01 到 ST-09 完整溯源链。",
                        factorySafety = "• 严禁超重或偏载托盘入架防止货架失稳\n• 货位占用达 90%+ 时及时安排 WMS 按单出库\n• 巡检货架立柱防撞护角完好",
                        partIds = new[] { "smart_rack_matrix" },
                        pivot = new Vector3(0f, 1.75f, 5.6f), yaw = 162f, pitch = 8f, dist = 7.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "06 WMS与灯塔", title = "06 · WMS 总控台、发光 HMI 与三色灯塔",
                        oneLine = "WMS/MES 总控台实时监测视觉良率、节拍与 16 货位占比，顶部三色灯塔联动全厂预警。",
                        inputMat = "全厂 MES / WMS 数据", action = "无人仓储闭环调度", outputMat = "三色状态与追溯日志",
                        summary = "汇总主车间 8 道纺纱工序产出并闭环调度二号车间质检、机械臂与堆垛机，构成黑灯工厂大脑。",
                        factorySafety = "• 熟记总控台紧急停止蘑菇按钮位置\n• 视觉判级算法门限由质量工程师锁定\n• 异常红灯报警必须确认现场无人后再远程复位",
                        partIds = new[] { "wms_console" },
                        pivot = new Vector3(2.35f, 1.25f, -3.45f), yaw = 148f, pitch = 11f, dist = 3.6f
                    }
                },
                faultScenarios = new[]
                {
                    new MachineFaultScenario
                    {
                        tabLabel = "A. 镜头积尘",
                        redTitle = "<color=#F87171>● 良率骤降 · 视觉隧道镜头积尘引发误判 (良率 84.2%!)</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · AI 视觉置信度下降，良率跌至 92.5%</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 镜头除尘校准完成，视觉良率重回 97.8%</color>",
                        initialPromptRed = "第 1 步：AI 视觉隧道镜头蒙尘产生大量误剔报警！先点「停机锁线」再清洁镜头。",
                        initialPromptAmber = "黄灯预警：视觉识别置信度走低，请先「停机锁线」清洁相机镜头与频闪补光环。",
                        stepsRed = new[] { "1. 停机锁线(LOTO)停止输送带与频闪激光源", "2. 打开透明侧罩用无尘气吹与镜布清洁 4 组工业镜头", "3. 运行标准白板自校准确认 99.6% 检出率", "4. 恢复产线验看视觉良率回升至 97.8%" },
                        stepsAmber = new[] { "1. 停机锁线暂停上料与激光频闪", "2. 无尘清洁镜头表面飞花微尘", "3. 触发视觉自检白板校准", "4. 恢复产线验看绿灯" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机锁线", restartBtnLabel = "恢复开机", primaryBtnLabel = "清洁镜头", secondaryBtnLabel = "白板校准",
                        violationPrimaryMsg = "输送带与强频闪激光源仍在带电运行！严禁运转中开罩伸手擦拭镜头，请先【停机锁线】！",
                        violationSecondaryMsg = "尚未清除镜头表面积尘，直接白板校准无法恢复识别精度！",
                        step1Feedback = "第 2 步：已安全停机锁线！请点击「清洁镜头」无尘拭净 4 组工业相机。",
                        step2Feedback = "第 3 步：镜头洁净透亮！请点击「白板校准」重置 AI 视觉色差基准。",
                        step3Feedback = "第 4 步：AI 视觉校准达标！点击「恢复开机」验看良率重回 97.8%。",
                        resolvedFeedback = "排障满分！AI 视觉质检精准高效，合格大筒子纱持续送往六轴码垛臂。",
                        stopPartIds = new[] { "wms_console" }, primaryPartIds = new[] { "ai_vision_tunnel" }, secondaryPartIds = new[] { "ai_vision_tunnel" },
                        pivot = new Vector3(0f, 1.25f, -3.2f), yaw = 155f, pitch = 11f, dist = 4.2f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "B. 机械臂抓偏",
                        redTitle = "<color=#F87171>● 红灯急停 · 六轴机械臂夹爪抓偏歪筒触发碰撞保护</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯前兆 · 气动夹爪定位偏移预警，节拍波动</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 歪筒已清、机械臂归零恢复高速码垛</color>",
                        initialPromptRed = "第 1 步：六轴机械臂夹爪处发生歪筒卡阻！严禁带电踏入机械臂围栏，立刻「停机上锁」。",
                        initialPromptAmber = "黄灯预警：夹爪定位偏移趋势显现，先「停机上锁」复核歪筒与气动夹爪对中。",
                        stepsRed = new[] { "1. 拍下急停并挂牌上锁(LOTO)彻底断开六轴伺服使能", "2. 确认伺服掉电后进入清理歪倒纱筒并复位柔性夹爪", "3. 撤离安全围栏后执行六轴机械臂回零自检", "4. 恢复 1800 筒/h 自动分拣码垛" },
                        stepsAmber = new[] { "1. 停机上锁断开机械臂伺服使能", "2. 校核气动夹爪中心与气压", "3. 执行机械臂低速回零验证", "4. 恢复运转验看绿灯" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "清歪筒复位", secondaryBtnLabel = "六轴回零",
                        violationPrimaryMsg = "六轴工业机械臂伺服仍处于使能状态！严禁带电进入作业半径，请先【停机上锁】！",
                        violationSecondaryMsg = "尚未清除歪倒卡阻的纱筒，强行回零将导致机械臂二次撞机！",
                        step1Feedback = "第 2 步：六轴伺服已断电上锁！请点击「清歪筒复位」安全移除歪筒。",
                        step2Feedback = "第 3 步：工位已清空且人员撤离围栏！请点击「六轴回零」自检。",
                        step3Feedback = "第 4 步：六轴归零精准平滑！点击「恢复开机」恢复智能分拣码垛。",
                        resolvedFeedback = "排障满分！六轴机械臂平稳码垛，合格成品托盘顺利移交堆垛机。",
                        stopPartIds = new[] { "wms_console" }, primaryPartIds = new[] { "robot_arm_sorter" }, secondaryPartIds = new[] { "robot_arm_sorter" },
                        pivot = new Vector3(-0.75f, 1.25f, -0.15f), yaw = 232f, pitch = 13f, dist = 4.2f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "C. 货位超载",
                        redTitle = "<color=#F87171>● 仓储满载 · 16 货位占满 15/16 触发堆垛机阻塞告警</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯库存预警 · 立体库货位达 15/16，请调度出库</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · WMS 批量出库释放货位，堆垛机恢复畅通</color>",
                        initialPromptRed = "第 1 步：立体库货位逼近饱和 (15/16) 且堆垛机阻塞亮红！先点「巡检货架」核对矩阵。",
                        initialPromptAmber = "黄灯库存预警：立体库已占 15/16！可直接点「WMS 调度出库」释放空位，或先巡检演练。",
                        stepsRed = new[] { "1. 巡检立体库 16 货位指示灯核对饱和货位号", "2. 停机锁止巷道堆垛机解除货叉阻塞联锁", "3. 下发 WMS 批量出库指令释放 4 个标准空货位", "4. 恢复堆垛机运行验看货位回归 11/16 绿灯" },
                        stepsAmber = new[] { "1. 识别黄灯饱和预警 (15/16)", "2. 直接点「WMS 调度出库」按单腾空货位", "3. 确认 4×4 孪生货位矩阵实时刷新", "4. （可切红灯演练堆垛机阻塞排障）" },
                        inspectFirst = true, amberShortcutSecondary = true,
                        stopBtnLabel = "停机锁轨", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检货架", secondaryBtnLabel = "WMS 调度出库",
                        violationPrimaryMsg = "堆垛机巷道为绝对无人禁入区，请按 SOP 远程巡检与锁轨处置！",
                        violationSecondaryMsg = "红灯货叉阻塞时必须先巡检确认并【停机锁轨】解阻塞，再下发 WMS 出库！",
                        step1Feedback = "第 2 步：已核对 15/16 饱和货位！请点击「停机锁轨」解锁货叉，再点「WMS 调度出库」。",
                        step2Feedback = "第 3 步：巷道已锁停解阻塞！请点击「WMS 调度出库」释放空闲货位。",
                        step3Feedback = "第 4 步：货位已释放至 11/16！点击「恢复开机」恢复堆垛机三轴巡航。",
                        resolvedFeedback = "排障满分！16 货位数字孪生矩阵与立体库实体 1:1 实时同步，全厂闭环畅通！",
                        stopPartIds = new[] { "wms_console" }, primaryPartIds = new[] { "smart_rack_matrix" }, secondaryPartIds = new[] { "asrs_stacker_crane" },
                        pivot = new Vector3(0f, 1.65f, 4.8f), yaw = 164f, pitch = 9f, dist = 6.6f
                    }
                },
                quizQuestions = new[]
                {
                    new MachineQuizQuestion
                    {
                        question = "二号车间 AI 视觉检测隧道对大筒子纱执行 360° 扫描的核心检测项目是？",
                        options = new[] { "A. 筒纱表面污渍、色差、端面塌边成型不良并实时输出分流指令", "B. 重新将筒纱拆解回棉花包", "C. 增加纱线含杂率" },
                        correctIndex = 0, focusPartId = "ai_vision_tunnel",
                        pivot = new Vector3(0f, 1.25f, -3.2f), yaw = 155f, pitch = 11f, dist = 4.2f,
                        explanation = "高帧率工业相机结合深度学习视觉自动识别油污、色差与成型疵点，确保出厂成品 100% 达标。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "六轴工业分拣机械臂发生歪筒抓偏报警时，进入围栏处置前必须做到？",
                        options = new[] { "A. 拍下急停并挂牌上锁(LOTO)彻底断开六轴伺服使能后方可进入", "B. 趁机械臂停顿瞬间快速伸手扶正纱筒", "C. 拆除安全围栏光幕方便随时进出" },
                        correctIndex = 0, focusPartId = "robot_arm_sorter",
                        pivot = new Vector3(-0.60f, 1.28f, -0.45f), yaw = 154f, pitch = 12f, dist = 4.4f,
                        explanation = "工业机械臂伺服使能状态下随时可能高速触发动作，严禁带电进入其作业包络半径。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "关于自动化立体库三轴有轨堆垛机巷道的安全管理规定，正确的是？",
                        options = new[] { "A. 堆垛机巷道属于无人禁入区，检修必须断电锁轨并挂牌", "B. 工作人员可随意穿过运行中的堆垛机巷道抄近路", "C. 可超重堆放托盘节省货位" },
                        correctIndex = 0, focusPartId = "asrs_stacker_crane",
                        pivot = new Vector3(0f, 1.65f, 4.8f), yaw = 166f, pitch = 9f, dist = 6.2f,
                        explanation = "高速重型堆垛机在狭窄巷道内沿轨运行，严禁任何人员在通电运行状态踏入巷道。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "本系统中 16 货位立体货架与主界面左侧 4×4 货位矩阵之间的关系是？",
                        options = new[] { "A. 1:1 数字孪生实时映射，货架实体托盘与发光指示灯随 WMS 状态同步变化", "B. 毫无关联的静态装饰画", "C. 仅能手动填写纸质台账" },
                        correctIndex = 0, focusPartId = "smart_rack_matrix",
                        pivot = new Vector3(0f, 1.75f, 5.6f), yaw = 162f, pitch = 8f, dist = 7.2f,
                        explanation = "每个货位实体托盘及状态灯与 SimulationState.warehouseSlotStates 1:1 绑定，实现虚实同步追溯。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "从 ST-01 抓棉开松到 ST-09 视觉检测入库，整座棉纺数字孪生工厂的核心闭环价值是？",
                        options = new[] { "A. 实现全流程无人化物料贯通、工艺质量闭环监控与批次全链路追溯", "B. 只展示单一孤立设备的静态外观", "C. 取消所有安全防护与检验工序" },
                        correctIndex = 0, focusPartId = "wms_console",
                        pivot = new Vector3(2.35f, 1.25f, -3.45f), yaw = 148f, pitch = 11f, dist = 3.6f,
                        explanation = "九大工序经八段物流与 MES/WMS 数据底座完整贯通，构建了高度透明、安全可控的智能纺纱黑灯工厂。"
                    }
                }
            };
        }
    }
}
