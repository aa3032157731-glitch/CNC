using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>将已有梳棉动画、物料和风格控制器适配为统一工位，保留原预制体绑定。</summary>
    public class ST03_CardingUnitAdapter : MonoBehaviour, IFactoryMachineUnit, IMaterialBatchProducer
    {
        public TrainAR_CardingAnimator cardingAnimator;
        public TrainAR_MaterialFlowAnimator materialFlowAnimator;
        public TrainAR_StyleSwitcher styleSwitcher;

        [Range(0f, 1f)] public float upstreamFeedFactor = 1.0f;

        private bool _faultActive;
        private static MachineTrainingProfile _cachedProfile;

        private static readonly Color ColMint = new Color(0.22f, 0.88f, 0.62f, 1f);
        private static readonly Color ColAmber = new Color(0.99f, 0.76f, 0.22f, 1f);
        private static readonly Color ColDanger = new Color(0.98f, 0.42f, 0.42f, 1f);

        private void Awake()
        {
            if (cardingAnimator == null) cardingAnimator = GetComponent<TrainAR_CardingAnimator>();
            if (materialFlowAnimator == null) materialFlowAnimator = GetComponent<TrainAR_MaterialFlowAnimator>();
            if (styleSwitcher == null) styleSwitcher = GetComponent<TrainAR_StyleSwitcher>();
        }

        public int StationIndex => 2;
        public Transform MachineRoot => transform;
        public MachineTrainingProfile Profile => _cachedProfile ?? (_cachedProfile = BuildProfile());

        public TrainARViewMode CurrentViewMode => cardingAnimator != null ? cardingAnimator.viewMode : TrainARViewMode.Cutaway;
        public bool IsRunning
        {
            get => cardingAnimator != null && cardingAnimator.isRunning;
            set { if (cardingAnimator != null) cardingAnimator.isRunning = value; }
        }
        public float SpeedScale
        {
            get => cardingAnimator != null ? cardingAnimator.speedScale : 1f;
            set { if (cardingAnimator != null) cardingAnimator.speedScale = value; }
        }
        public float UpstreamFeedFactor
        {
            get => upstreamFeedFactor;
            set
            {
                upstreamFeedFactor = Mathf.Clamp01(value);
                if (!_faultActive && materialFlowAnimator != null)
                {
                    materialFlowAnimator.beaconState = upstreamFeedFactor < 0.25f
                        ? CardingBeaconState.AmberWarning
                        : CardingBeaconState.GreenNormal;
                }
            }
        }
        public float OutputDeliveryRate =>
            (IsRunning && !_faultActive && (materialFlowAnimator == null || (!materialFlowAnimator.calenderJamFault && !materialFlowAnimator.canOverflowFault)))
            ? Mathf.Clamp01(SpeedScale * Mathf.Max(0.2f, upstreamFeedFactor))
            : 0f;

        // 圈条器装满后，链路 3 的车辆可取走条筒
        public float OutputFillProgress => materialFlowAnimator != null ? materialFlowAnimator.canFillProgress : 0.65f;
        public bool IsBatchReadyForPickup => IsRunning && !_faultActive && materialFlowAnimator != null && materialFlowAnimator.IsCanFullWaitingForAgv;
        public Vector3 GetOutputTransferWorldPos() => transform.TransformPoint(new Vector3(1.96f, 0f, 0f));
        public void NotifyBatchPickedUp()
        {
            if (materialFlowAnimator != null)
                materialFlowAnimator.ResetEmptyCan();
        }

        public bool SupportsDoffAction => true;
        public string DoffButtonLabel
        {
            get
            {
                int pct = materialFlowAnimator != null ? Mathf.RoundToInt(materialFlowAnimator.canFillProgress * 100f) : 65;
                return $"换筒 · {pct}%";
            }
        }
        public bool SupportsStyleSwitch => styleSwitcher != null;
        public string StyleButtonLabel =>
            (styleSwitcher != null && styleSwitcher.activeStyle == VisualRenderStyle.TrainARStylized)
            ? "TrainAR 卡通" : "写实 PBR";

        public void SetViewMode(TrainARViewMode mode)
        {
            if (cardingAnimator != null) cardingAnimator.SetViewMode(mode);
        }

        public void SetFocusedParts(string[] partIds)
        {
            if (cardingAnimator != null) cardingAnimator.SetFocusedParts(partIds);
        }

        public string ResolvePartIdFromCollider(Transform hitTransform)
        {
            return cardingAnimator != null ? cardingAnimator.ResolvePartIdFromCollider(hitTransform) : "";
        }

        public void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved)
        {
            _faultActive = !resolved;
            if (cardingAnimator == null || materialFlowAnimator == null) return;

            if (resolved)
            {
                cardingAnimator.isRunning = true;
                cardingAnimator.speedScale = 1.0f;
                cardingAnimator.flatGaugeMm = 0.20f;
                if (scenarioIdx == 2) materialFlowAnimator.ResetEmptyCan();
                materialFlowAnimator.ClearAllFaultVisuals();
                materialFlowAnimator.autoCycleCanFill = true;
                materialFlowAnimator.ApplyAllImmediate(scenarioIdx == 2 ? 0.08f : 0.62f, 0.45f);
                return;
            }

            materialFlowAnimator.autoCycleCanFill = false;

            if (scenarioIdx == 0) // 工况 A，压辊堵花
            {
                cardingAnimator.flatGaugeMm = 0.20f;
                if (sopStep == 0)
                {
                    cardingAnimator.isRunning = true;
                    cardingAnimator.speedScale = escalatedToRed ? 0.18f : 0.85f;
                    materialFlowAnimator.SetCanFill(0.58f);
                    materialFlowAnimator.SetFaultVisuals(!escalatedToRed, escalatedToRed, false,
                        escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning);
                }
                else if (sopStep == 1)
                {
                    cardingAnimator.isRunning = false;
                }
                else if (sopStep == 2)
                {
                    cardingAnimator.isRunning = false;
                    materialFlowAnimator.SetFaultVisuals(false, false, false, CardingBeaconState.AmberWarning);
                }
                else if (sopStep >= 3)
                {
                    cardingAnimator.isRunning = true;
                    cardingAnimator.speedScale = 0.38f;
                    materialFlowAnimator.SetFaultVisuals(false, false, false, CardingBeaconState.AmberWarning);
                }
            }
            else if (scenarioIdx == 1) // 工况 B，棉结增加，先巡检再校距
            {
                if (sopStep == 0)
                {
                    cardingAnimator.isRunning = true;
                    cardingAnimator.speedScale = 1.0f;
                    cardingAnimator.flatGaugeMm = escalatedToRed ? 0.33f : 0.29f;
                    materialFlowAnimator.SetCanFill(0.62f);
                    materialFlowAnimator.SetFaultVisuals(false, false, false,
                        escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning);
                    materialFlowAnimator.ApplyAllImmediate(0.62f, 0.45f);
                }
                else if (sopStep == 1)
                {
                    cardingAnimator.SetFocusedPart("doffer");
                }
                else if (sopStep == 2)
                {
                    cardingAnimator.isRunning = false;
                }
                else if (sopStep >= 3)
                {
                    cardingAnimator.isRunning = false;
                    cardingAnimator.flatGaugeMm = 0.20f;
                    cardingAnimator.SetFocusedPart("revolving_flats");
                    materialFlowAnimator.ApplyAllImmediate(0.62f, 0.45f);
                }
            }
            else // 工况 C，满筒溢条
            {
                cardingAnimator.flatGaugeMm = 0.20f;
                if (sopStep == 0)
                {
                    cardingAnimator.isRunning = !escalatedToRed;
                    cardingAnimator.speedScale = 1.0f;
                    float fill = escalatedToRed ? 1.0f : 0.94f;
                    materialFlowAnimator.SetCanFill(fill);
                    materialFlowAnimator.SetFaultVisuals(false, false, escalatedToRed,
                        escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning);
                    materialFlowAnimator.ApplyAllImmediate(fill, 0.50f);
                }
                else if (sopStep == 1)
                {
                    cardingAnimator.isRunning = false;
                }
                else if (sopStep >= 2)
                {
                    cardingAnimator.isRunning = false;
                    materialFlowAnimator.SetFaultVisuals(false, false, false, CardingBeaconState.AmberWarning);
                }
            }
        }

        public void ClearAllFaultVisuals()
        {
            _faultActive = false;
            if (materialFlowAnimator != null)
            {
                materialFlowAnimator.ClearAllFaultVisuals();
                materialFlowAnimator.autoCycleCanFill = true;
                materialFlowAnimator.SetLooseParticlesVisible(true);
            }
            if (cardingAnimator != null)
            {
                cardingAnimator.SetFocusedPart("");
                cardingAnimator.speedScale = 1.0f;
                cardingAnimator.isRunning = true;
                cardingAnimator.flatGaugeMm = 0.20f;
            }
        }

        public void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2)
        {
            float rpm = cardingAnimator != null ? cardingAnimator.cylinderRpm : 500f;
            float doff = cardingAnimator != null ? cardingAnimator.dofferSpeedMpm : 100f;
            float gauge = cardingAnimator != null ? cardingAnimator.flatGaugeMm : 0.20f;
            bool stopped = cardingAnimator != null && !cardingAnimator.isRunning;

            c0 = stopped ? "锡林 已刹停" : $"锡林 {rpm:F0}r";
            col0 = stopped ? ColAmber : ColMint;

            bool jamNow = scenarioIdx == 0 && !resolved;
            c1 = stopped ? "道夫 已停机" : (jamNow ? "压辊 堵花!" : $"道夫 {doff:F0}m");
            col1 = (stopped || jamNow) ? ColDanger : ColMint;

            bool gaugeBad = gauge > 0.25f;
            c2 = gaugeBad ? $"隔距 {gauge:F2}!" : $"隔距 {gauge:F2}mm";
            col2 = gaugeBad ? ColDanger : ColMint;
        }

        public void TriggerDoffOrResetCycle()
        {
            if (materialFlowAnimator != null) materialFlowAnimator.ResetEmptyCan();
        }

        public void ToggleVisualStyle()
        {
            if (styleSwitcher == null) return;
            var next = styleSwitcher.activeStyle == VisualRenderStyle.RealisticPBR
                ? VisualRenderStyle.TrainARStylized
                : VisualRenderStyle.RealisticPBR;
            styleSwitcher.ApplyStyle(next);
        }

        public void ApplyDistanceLod(int lodTier)
        {
            if (materialFlowAnimator != null)
                materialFlowAnimator.SetLooseParticlesVisible(lodTier == 0);
        }

        private static MachineTrainingProfile BuildProfile()
        {
            return new MachineTrainingProfile
            {
                stationIndex = 2,
                deviceName = "高产梳棉机",
                toolsTitle = "梳棉机视角与剖视工具",
                overviewPivot = new Vector3(0.08f, 0.96f, 0.0f),
                overviewYaw = 158f,
                overviewPitch = 13.0f,
                overviewDist = 6.45f,
                structureStages = new[]
                {
                    new MachineStructureStage
                    {
                        shortName = "01 喂棉箱", title = "01 · 喂棉箱与给棉罗拉",
                        oneLine = "原棉层均匀沉降并由给棉罗拉稳定握持喂入；严禁运转时伸手清理喂棉口。",
                        inputMat = "清花原棉层", action = "定量均匀喂入", outputMat = "握持均匀棉须",
                        summary = "将松散原棉整理为均匀棉层，经给棉板与沟槽给棉罗拉连续定量输送给刺辊。",
                        factorySafety = "• 巡检：观察原棉层均匀连续下移，防堵箱断棉\n• 红线：严禁给棉罗拉运转时伸手清理喂棉口\n• 处置：给棉过载跳动须立即停机排查硬物",
                        partIds = new[] { "feed_chute" },
                        pivot = new Vector3(-1.18f, 1.10f, 0f), yaw = 164f, pitch = 11f, dist = 3.25f
                    },
                    new MachineStructureStage
                    {
                        shortName = "02 刺辊除杂", title = "02 · 高速刺辊与黄铜除尘刀",
                        oneLine = "锯齿刺辊高速预分梳，下方双黄铜除尘刀排出棉籽壳；运转中严禁开落杂门。",
                        inputMat = "握持棉须层", action = "高速打击 · 早落除杂", outputMat = "开松棉束 + 落杂",
                        summary = "高速锯齿刺辊预分梳棉层，借离心力与除尘刀、漏底遵循“早落少碎”原则排除大杂。",
                        factorySafety = "• 巡检：确认落杂箱籽壳下落顺畅无反涌\n• 红线：刺辊高速锯齿危险区，严禁运转中开罩\n• 听诊：闻及金属撞击异响立刻拍下 HMI 急停",
                        partIds = new[] { "lickerin" },
                        pivot = new Vector3(-0.82f, 0.88f, 0f), yaw = 166f, pitch = 10f, dist = 2.95f
                    },
                    new MachineStructureStage
                    {
                        shortName = "03 主锡林", title = "03 · 主锡林大滚筒（整机心脏）",
                        oneLine = "大惯量高速主锡林承担核心单纤分梳；停机后必须等滚筒完全静止方可开罩。",
                        inputMat = "开松小棉束", action = "高速剥取 · 单纤分散", outputMat = "高速单纤维流",
                        summary = "六辐高刚性主锡林覆以密集金属针布，转速 500 r/min 且惯量极大，工艺转速由工艺单锁定。",
                        factorySafety = "• 红线：大惯量滚筒刹停慢，未完全静止严禁开罩\n• 巡检：关注 HMI 主轴承温度(≤50°C)与异响\n• 权限：核心转速工艺单锁定，挡车工不得私改",
                        partIds = new[] { "main_cylinder" },
                        pivot = new Vector3(-0.04f, 0.96f, 0f), yaw = 170f, pitch = 10f, dist = 3.35f
                    },
                    new MachineStructureStage
                    {
                        shortName = "04 回转盖板", title = "04 · 回转盖板精细分梳区",
                        oneLine = "26 块盖板沿曲轨与锡林相对精细分梳除棉结；严禁运转时调校黄铜隔距螺钉。",
                        inputMat = "锡林纤维流", action = "针齿交叉 · 单纤分梳", outputMat = "顺直单纤维层",
                        summary = "26 块活动盖板在主锡林上方缓慢回转，隔距约 0.20 mm，剔除棉结与短绒。",
                        factorySafety = "• 红线：严禁运转中触碰盖板链条或拧曲轨螺钉\n• 巡检：若道夫棉结激增，立即停机报保全校距\n• 清洁：定时清除回转链周边积花防止卡滞",
                        partIds = new[] { "revolving_flats" },
                        pivot = new Vector3(-0.04f, 1.42f, 0f), yaw = 166f, pitch = 12f, dist = 3.15f
                    },
                    new MachineStructureStage
                    {
                        shortName = "05 喇叭口压辊", title = "05 · 道夫棉网、集棉喇叭口与大压辊",
                        oneLine = "道夫薄棉网经黄铜喇叭口与大压辊收束成生条；堵花时必须先停机再清花生头。",
                        inputMat = "顺直单纤维层", action = "凝聚成网 · 集束成条", outputMat = "连续均匀生条",
                        summary = "低速道夫凝聚均匀棉网，经剥棉罗拉、黄铜喇叭口及带螺旋压簧的大压辊压实为连续生条。",
                        factorySafety = "• 高频：堵喇叭口或断条时须先停机清花再慢速生头\n• 红线：严禁带电用手掏大压辊与喇叭口绕花\n• 前兆：压簧剧跳或棉网云斑即堵花断条前兆",
                        partIds = new[] { "doffer" },
                        pivot = new Vector3(1.16f, 0.84f, 0f), yaw = 152f, pitch = 12f, dist = 3.05f
                    },
                    new MachineStructureStage
                    {
                        shortName = "06 圈条灯塔", title = "06 · 圈条器、剖视条筒与三色灯塔",
                        oneLine = "生条螺旋盘叠压下弹簧托盘；绿=正常 / 黄=满筒或质量预警 / 红=报警停机。",
                        inputMat = "连续均匀生条", action = "偏心斜管螺旋盘叠", outputMat = "满装生条筒",
                        summary = "偏心斜管将生条盘叠入筒并压缩底部 6 圈钢丝弹簧；顶塔三色灯与 HMI 实时告警。",
                        factorySafety = "• 灯塔：绿=运行，黄=预警提前干预，红=停机报警\n• 换筒：满度 >90% 亮黄灯时提前换空筒防溢条\n• 急停：遇险第一时间拍下前方 HMI 红色急停键",
                        partIds = new[] { "coiler", "console_ducts" },
                        pivot = new Vector3(1.48f, 1.04f, 0f), yaw = 148f, pitch = 12f, dist = 3.95f
                    }
                },
                faultScenarios = new[]
                {
                    new MachineFaultScenario
                    {
                        tabLabel = "A. 堵花清花",
                        redTitle = "<color=#F87171>● 红灯报警 · 喇叭口堵花 & 大压辊绕花</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯前兆 · 大压辊压簧剧跳 & 棉团积聚</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 喇叭口堵花排障通关</color>",
                        initialPromptRed = "第 1 步：请先点击「停机断电」锁停主传动，严禁带电清理堵花。",
                        initialPromptAmber = "黄灯前兆：压簧剧跳积棉！请规范点「停机断电」提前清花避免恶化。",
                        stepsRed = new[] { "1. 停机断电(LOTO)锁停主传动", "2. 确认静止后清理喇叭口堵花", "3. 慢速生头将棉网引入喇叭口", "4. 确认出条稳定后恢复高速开机" },
                        stepsAmber = new[] { "1. 停机断电(LOTO)锁停主传动", "2. 确认静止后清理积聚棉团", "3. 慢速生头确认棉网顺畅", "4. 恢复高速运转验看复绿" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机断电", restartBtnLabel = "恢复开机", primaryBtnLabel = "清理堵花", secondaryBtnLabel = "慢速生头",
                        violationPrimaryMsg = "严禁在压辊带电未锁停时手掏喇叭口堵花！请先点击【停机断电】！",
                        violationSecondaryMsg = "尚未停机清花，严禁直接生头开机！",
                        step1Feedback = "✓ 已断电锁机！第 2 步：安全点击「清理堵花」清除喇叭口棉团。",
                        step2Feedback = "✓ 堵花已清除！第 3 步：点击「慢速生头」低速将棉网重新引入。",
                        step3Feedback = "✓ 慢速生头平稳！第 4 步：点击「恢复开机」切回高速验收。",
                        resolvedFeedback = "✓ 工况 A 通关！堵花已清、三色灯复绿，点击右侧进入下一工况。",
                        stopPartIds = new[] { "console_ducts" }, primaryPartIds = new[] { "doffer" }, secondaryPartIds = new[] { "doffer" },
                        pivot = new Vector3(0.95f, 0.96f, 0f), yaw = 152f, pitch = 12f, dist = 4.35f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "B. 棉结校距",
                        redTitle = "<color=#F87171>● 质量报警 · 隔距跑偏 0.33mm 棉结超标</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 道夫棉网棉结上升</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 隔距 0.20mm 棉结已清零</color>",
                        initialPromptRed = "第 1 步：道夫棉网浮现琥珀色棉结，请先「巡检棉网」再停机校距。",
                        initialPromptAmber = "黄灯预警：道夫棉网棉结偏高，请先「巡检棉网」确认后停机校距。",
                        stepsRed = new[] { "1. 巡检道夫棉网确认棉结超标", "2. 停机挂牌上锁待主锡林刹停", "3. 用塞尺将曲轨螺钉校回 0.20mm", "4. 恢复高速开机验收棉结清零" },
                        stepsAmber = new[] { "1. 巡检道夫棉网确认棉结趋势", "2. 停机挂牌上锁待主锡林刹停", "3. 用塞尺复核隔距至 0.20mm", "4. 恢复高速运转验看复绿" },
                        inspectFirst = true, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检棉网", secondaryBtnLabel = "塞尺校距",
                        violationPrimaryMsg = "请按规范顺序执行巡检与停机操作。",
                        violationSecondaryMsg = "主锡林高速运转时严禁开罩用塞尺调隔距！请先【停机上锁】！",
                        step1Feedback = "✓ 已确认棉结超标！第 2 步：请先点击「停机上锁」待主锡林刹停。",
                        step2Feedback = "✓ 主锡林已断电刹停！第 3 步：点击「塞尺校距」校回 0.20 mm。",
                        step3Feedback = "✓ 已用塞尺校回 0.20 mm！第 4 步：点击「恢复开机」验看棉结清零。",
                        resolvedFeedback = "✓ 工况 B 通关！道夫棉网琥珀色棉结全部清零，点击进入下一工况。",
                        stopPartIds = new[] { "console_ducts" }, primaryPartIds = new[] { "doffer" }, secondaryPartIds = new[] { "revolving_flats" },
                        pivot = new Vector3(0.52f, 1.08f, 0f), yaw = 154f, pitch = 12f, dist = 4.45f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "C. 满筒溢条",
                        redTitle = "<color=#F87171>● 红灯溢条 · 条筒爆满卡死偏心斜管</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯满筒预警 · 条筒 94% 弹簧压底</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 空条筒就位且弹簧舒展</color>",
                        initialPromptRed = "第 1 步：溢条卡死斜管！依次点「停机断电」→「清理溢条」→「换空条筒」。",
                        initialPromptAmber = "黄灯预警：条筒满度 94%、弹簧压底！直接点「换空条筒」获预防满分！",
                        stepsRed = new[] { "1. 停机断电确认圈条盘静止", "2. 清理偏心斜管口溢条堵团", "3. 换入空条筒回弹弹簧复产", "（可在工况内切黄灯体验提前换筒）" },
                        stepsAmber = new[] { "1. 识别黄灯预警与 94% 满度", "2. 直接点「换空条筒」预防换筒", "3. 观察底部 6 圈钢丝弹簧回弹", "（可在工况内切红灯演练溢条排障）" },
                        inspectFirst = false, amberShortcutSecondary = true,
                        stopBtnLabel = "停机断电", restartBtnLabel = "恢复开机", primaryBtnLabel = "清理溢条", secondaryBtnLabel = "换空条筒",
                        violationPrimaryMsg = "严禁未停机锁电直接用手清理圈条器溢条！请先点击【停机断电】！",
                        violationSecondaryMsg = "溢条卡死斜管时须先停机清条，不可硬拉条筒！",
                        step1Feedback = "✓ 已断电锁机！第 2 步：点击「清理溢条」清出偏心斜管堵条。",
                        step2Feedback = "✓ 溢条已清空！第 3 步：点击「换空条筒」回弹弹簧并恢复生产。",
                        step3Feedback = "✓ 换筒完成！点击恢复开机完成验收。",
                        resolvedFeedback = "✓ 换筒完成、底部 6 圈弹簧回弹舒展！点击右侧进入上岗考核。",
                        stopPartIds = new[] { "console_ducts" }, primaryPartIds = new[] { "coiler" }, secondaryPartIds = new[] { "coiler" },
                        pivot = new Vector3(1.32f, 0.90f, 0f), yaw = 148f, pitch = 12f, dist = 4.25f
                    }
                },
                quizQuestions = new[]
                {
                    new MachineQuizQuestion
                    {
                        question = "第 1/5 题【安全红线】发现集棉喇叭口堵花或大压辊绕花时，第一步规范操作是？",
                        options = new[] { "A. 趁低速直接用手拽出棉团", "B. 立即停机断电，静止后清花再慢速生头", "C. 加大道夫速度把堵花硬拉过去" },
                        correctIndex = 1,
                        explanation = "严禁带电手掏绕花或堵团，极易引发手指卷入绞伤；必须严格按「停机断电 → 清花 → 慢速生头 → 提速」执行。",
                        focusPartId = "doffer", pivot = new Vector3(1.28f, 0.84f, 0f), yaw = 150f, pitch = 12f, dist = 3.25f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 2/5 题【安全红线】棉结激增需用塞尺校核锡林—盖板隔距时，必须遵守？",
                        options = new[] { "A. 停机挂牌上锁(LOTO)待主锡林静止后校准", "B. 保持运转以便实时观察棉结变化", "C. 由挡车工直接调高 HMI 主锡林转速" },
                        correctIndex = 0,
                        explanation = "主锡林大惯量高速旋转，必须停机挂牌上锁并等待完全静止后方可开罩校距；核心工艺参数受工艺单权限锁定。",
                        focusPartId = "revolving_flats", pivot = new Vector3(-0.04f, 1.38f, 0f), yaw = 164f, pitch = 12f, dist = 3.55f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 3/5 题 梳棉机顶塔三色警示灯（绿 / 黄 / 红）分别代表什么工况？",
                        options = new[] { "A. 绿=停机、黄=正常、红=满筒", "B. 绿=正常、黄=前兆预警、红=报警停机", "C. 仅作照明指示无工艺报警含义" },
                        correctIndex = 1,
                        explanation = "黄灯前兆预警（如 94% 满筒或棉结上升）提示提前干预，可有效避免恶化为红灯停机事故。",
                        focusPartId = "console_ducts", pivot = new Vector3(0.42f, 1.68f, 0f), yaw = 154f, pitch = 12f, dist = 3.85f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 4/5 题 刺辊下方配置两把黄铜除尘刀与落杂区的主要工艺目的是？",
                        options = new[] { "A. 提高原棉含水率", "B. “早落少碎”，进锡林前优先排出籽壳大杂", "C. 给生条施加永久强捻度" },
                        correctIndex = 1,
                        explanation = "大颗粒杂质若带入高速锡林—盖板区会被击碎成微杂并轧伤金属针布，必须在刺辊区及早排除。",
                        focusPartId = "lickerin", pivot = new Vector3(-0.82f, 0.88f, 0f), yaw = 165f, pitch = 11f, dist = 3.25f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 5/5 题 当条筒满度超 90% 亮起黄灯预警时，最规范高效的处置是？",
                        options = new[] { "A. 等溢条顶死圈条盘红灯停机再处理", "B. 黄灯阶段及时换入空筒，避免溢条停机", "C. 拆掉筒底弹簧让条子装得更满" },
                        correctIndex = 1,
                        explanation = "及时响应黄灯满筒预警更换空筒（弹簧回弹舒展），既保连续高产，又防止溢条卡死偏心斜管。",
                        focusPartId = "coiler", pivot = new Vector3(1.78f, 0.80f, 0f), yaw = 144f, pitch = 13f, dist = 3.35f
                    }
                }
            };
        }
    }
}
