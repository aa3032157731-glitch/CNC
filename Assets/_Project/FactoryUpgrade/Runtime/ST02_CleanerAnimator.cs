using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>重杂分离与多级除杂机的传动、落杂及故障演示。</summary>
    public class ST02_CleanerAnimator : FactoryMachineUnitBase
    {
        [Header("Rotating Mechanical Drums")]
        public Transform condenserDrum;
        public Transform primarySpikedBeater;
        public Transform porcupineBeater;
        public Transform dustFanRotor;

        [Header("Dynamic Material & Impurity Flow")]
        public Transform[] inletCottonFlocks;
        public Transform[] heavyTrashChunks;
        public Transform[] beaterSwirlTufts;
        public Transform[] gridImpurityMotes;
        public Transform[] outletCleanFlocks;
        public Transform heavyTrashMound;
        public Transform gridTrashMound;

        [Header("3D Fault Visuals")]
        public GameObject faultMetalSparkBurst;
        public GameObject faultWhiteLintOverflow;
        public GameObject faultCondenserPlug;

        [Header("Process Readouts")]
        public float beaterRpm = 780f;
        public float suctionPressurePa = -550f;
        public float wasteLintPct = 2.1f;
        [Range(0f, 1f)] public float trashBinFill = 0.42f;

        private float _inletPhase;
        private float _heavyTime;
        private float _swirlPhase;
        private float _moteTime;
        private float _outletPhase;

        private bool _faultSparkActive;
        private bool _faultWhiteLintActive;
        private bool _faultPlugActive;
        private static MachineTrainingProfile _cachedProfile;

        private static readonly Color ColMint = new Color(0.22f, 0.88f, 0.62f, 1f);
        private static readonly Color ColAmber = new Color(0.99f, 0.76f, 0.22f, 1f);
        private static readonly Color ColDanger = new Color(0.98f, 0.42f, 0.42f, 1f);

        public override int StationIndex => 1;
        public override MachineTrainingProfile Profile => _cachedProfile ?? (_cachedProfile = BuildProfile());
        public override bool SupportsDoffAction => true;
        public override string DoffButtonLabel => "清空落杂箱";

        public Vector3 GetInletFlangeWorldPos() => transform.TransformPoint(new Vector3(-1.30f, 2.66f, 0f));
        public Vector3 GetOutletFlangeWorldPos() => transform.TransformPoint(new Vector3(1.30f, 2.60f, 0f));

        public void ApplyAllImmediate(float phase = 0.32f)
        {
            _inletPhase = phase;
            _heavyTime = phase * 3.5f;
            _swirlPhase = phase;
            _moteTime = phase * 4.2f;
            _outletPhase = phase;

            UpdateInletFlocks(true);
            UpdateHeavyTrash(true);
            UpdateBeaterSwirl(true);
            UpdateGridMotes(true);
            UpdateOutletFlocks(true);
            UpdateTrashMounds();
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void TriggerDoffOrResetCycle()
        {
            _faultWhiteLintActive = false;
            wasteLintPct = 2.1f;
            trashBinFill = 0.08f;
            UpdateTrashMounds();
            UpdateFaultObjects();
        }

        private void UpdateTrashMounds()
        {
            float s = Mathf.Lerp(0.18f, 1.0f, trashBinFill);
            if (heavyTrashMound != null) heavyTrashMound.localScale = new Vector3(1f, s, 1f);
            if (gridTrashMound != null) gridTrashMound.localScale = new Vector3(1f, s, 1f);
        }

        protected override void TickKinematics(float dtScaled, bool fullDetail)
        {
            if (dtScaled > 0.0001f)
            {
                float rScale = beaterRpm / 780f;
                if (condenserDrum != null) condenserDrum.Rotate(0f, 0f, -65f * dtScaled, Space.Self);
                if (primarySpikedBeater != null) primarySpikedBeater.Rotate(0f, 0f, -290f * dtScaled * rScale, Space.Self);
                if (porcupineBeater != null) porcupineBeater.Rotate(0f, 0f, +330f * dtScaled * rScale, Space.Self);
                if (dustFanRotor != null) dustFanRotor.Rotate(0f, 0f, -420f * dtScaled, Space.Self);

                _inletPhase = (_inletPhase + dtScaled * 0.75f) % 1f;
                _heavyTime += dtScaled * 1.1f;
                _swirlPhase = (_swirlPhase + dtScaled * 0.95f * rScale) % 1f;
                _moteTime += dtScaled * 1.45f * rScale;
                _outletPhase = (_outletPhase + dtScaled * 0.85f) % 1f;
                trashBinFill += dtScaled * 0.048f * rScale;
                if (trashBinFill >= 1.0f) trashBinFill = 0.08f;
            }

            bool activeFlow = fullDetail && isRunning && !_faultPlugActive;
            UpdateInletFlocks(activeFlow);
            UpdateHeavyTrash(activeFlow);
            UpdateBeaterSwirl(activeFlow);
            UpdateGridMotes(activeFlow);
            UpdateOutletFlocks(activeFlow && !_faultBlockingOutput);
            UpdateTrashMounds();
            UpdateFaultObjects();
        }

        private void UpdateInletFlocks(bool active)
        {
            if (inletCottonFlocks == null) return;
            int n = inletCottonFlocks.Length;
            for (int i = 0; i < n; i++)
            {
                var f = inletCottonFlocks[i];
                if (f == null) continue;
                f.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((i / (float)n) + _inletPhase) % 1f;
                float y = Mathf.Lerp(2.45f, 1.38f, u);
                float x = -1.30f + Mathf.Sin(u * 5f + i) * 0.11f;
                float z = Mathf.Cos(i * 7.3f) * 0.18f;
                f.localPosition = new Vector3(x, y, z);
                f.localRotation = Quaternion.Euler(u * 210f, i * 47f, 0f);
                float s = Mathf.Clamp01(u * 8f) * Mathf.Clamp01((1f - u) * 8f);
                f.localScale = Vector3.one * s;
            }
        }

        private void UpdateHeavyTrash(bool active)
        {
            if (heavyTrashChunks == null) return;
            int n = heavyTrashChunks.Length;
            for (int i = 0; i < n; i++)
            {
                var c = heavyTrashChunks[i];
                if (c == null) continue;
                c.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((_heavyTime * 0.5f) + i / (float)n) % 1f;
                float x = -1.16f + Mathf.Sin(i * 9.7f) * 0.14f;
                float y = 1.38f - 0.12f * u - 0.82f * u * u;
                float z = Mathf.Lerp(-0.34f, 0.22f, 0.5f + 0.5f * Mathf.Sin(i * 13.1f));
                c.localPosition = new Vector3(x, y, z);
                c.localRotation = Quaternion.Euler(u * 480f + i * 33f, u * 310f, i * 61f);
                float fade = Mathf.Clamp01(u * 10f) * Mathf.Clamp01((1f - u) * 6f);
                c.localScale = Vector3.one * (0.9f + 0.4f * (i % 3) * 0.3f) * fade;
            }
        }

        private void UpdateBeaterSwirl(bool active)
        {
            if (beaterSwirlTufts == null) return;
            int n = beaterSwirlTufts.Length;
            for (int i = 0; i < n; i++)
            {
                var t = beaterSwirlTufts[i];
                if (t == null) continue;
                t.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((i / (float)n) + _swirlPhase) % 1f;
                float z = Mathf.Sin(i * 15.3f) * 0.34f;
                Vector2 xy;
                if (u < 0.5f)
                {
                    float a = Mathf.Lerp(175f, 15f, u / 0.5f) * Mathf.Deg2Rad;
                    xy = new Vector2(-0.32f, 1.14f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.39f;
                }
                else
                {
                    float a = Mathf.Lerp(165f, 10f, (u - 0.5f) / 0.5f) * Mathf.Deg2Rad;
                    xy = new Vector2(0.54f, 1.18f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.41f;
                }
                t.localPosition = new Vector3(xy.x, xy.y, z);
                t.localRotation = Quaternion.Euler(0f, 0f, u * 360f);
                float fade = Mathf.Clamp01(u * 12f) * Mathf.Clamp01((1f - u) * 12f);
                t.localScale = new Vector3(1.1f, 0.72f, 1.0f) * fade;
            }
        }

        private void UpdateGridMotes(bool active)
        {
            if (gridImpurityMotes == null) return;
            int n = gridImpurityMotes.Length;
            for (int i = 0; i < n; i++)
            {
                var m = gridImpurityMotes[i];
                if (m == null) continue;
                m.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((_moteTime * 0.55f) + (i / (float)n) * 1.31f) % 1f;
                float baseX = (i % 2 == 0) ? -0.32f : 0.54f;
                float x = baseX + Mathf.Sin(i * 11.4f) * 0.28f;
                float y = 0.74f - 0.08f * u - 0.34f * u * u;
                float z = Mathf.Lerp(-0.36f, 0.24f, 0.5f + 0.5f * Mathf.Cos(i * 17.9f));
                m.localPosition = new Vector3(x, y, z);
                m.localRotation = Quaternion.Euler(u * 400f, i * 43f, u * 260f);
                float fade = Mathf.Clamp01(u * 9f) * Mathf.Clamp01((1f - u) * 6f);
                m.localScale = Vector3.one * fade;
            }
        }

        private void UpdateOutletFlocks(bool active)
        {
            if (outletCleanFlocks == null) return;
            int n = outletCleanFlocks.Length;
            for (int i = 0; i < n; i++)
            {
                var f = outletCleanFlocks[i];
                if (f == null) continue;
                f.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((i / (float)n) + _outletPhase) % 1f;
                float y = Mathf.Lerp(1.12f, 2.52f, u);
                float x = 1.30f + Mathf.Cos(u * 9f + i * 1.9f) * 0.08f;
                float z = Mathf.Sin(u * 9f + i * 1.9f) * 0.08f;
                f.localPosition = new Vector3(x, y, z);
                f.localRotation = Quaternion.Euler(u * 290f, i * 39f, 0f);
                float fade = Mathf.Clamp01(u * 8f) * Mathf.Clamp01((1f - u) * 8f);
                f.localScale = Vector3.one * fade;
            }
        }

        private void UpdateFaultObjects()
        {
            float pulse = Application.isPlaying ? (0.88f + 0.22f * Mathf.Sin(Time.time * 18f)) : 1f;
            if (faultMetalSparkBurst != null)
            {
                faultMetalSparkBurst.SetActive(_faultSparkActive);
                if (_faultSparkActive)
                {
                    faultMetalSparkBurst.transform.localScale = Vector3.one * pulse;
                    if (Application.isPlaying) faultMetalSparkBurst.transform.Rotate(0f, 190f * Time.deltaTime, 120f * Time.deltaTime);
                }
            }
            if (faultWhiteLintOverflow != null)
                faultWhiteLintOverflow.SetActive(_faultWhiteLintActive);
            if (faultCondenserPlug != null)
            {
                faultCondenserPlug.SetActive(_faultPlugActive);
                if (_faultPlugActive)
                    faultCondenserPlug.transform.localScale = Vector3.one * (0.96f + 0.05f * Mathf.Sin(Time.time * 9f));
            }
        }

        public override void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved)
        {
            if (resolved)
            {
                ClearAllFaultVisuals();
                return;
            }

            _faultSparkActive = false;
            _faultWhiteLintActive = false;
            _faultPlugActive = false;
            beaterRpm = 780f;
            suctionPressurePa = -550f;
            wasteLintPct = 2.1f;

            if (scenarioIdx == 0) // 工况 A，金属碰撞引发急停
            {
                _faultBlockingOutput = true;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.22f : 0.72f;
                    _faultSparkActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultSparkActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultSparkActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.45f; _faultSparkActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else if (scenarioIdx == 1) // 工况 B，尘棒角度异常，先巡检
            {
                wasteLintPct = sopStep < 3 ? (escalatedToRed ? 9.4f : 5.8f) : 2.1f;
                _faultWhiteLintActive = sopStep < 3;
                _faultBlockingOutput = false;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = 1.0f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "grid_bars" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultWhiteLintActive = false; wasteLintPct = 2.1f;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else // 工况 C，负压不足导致堵棉
            {
                _faultBlockingOutput = sopStep < 2;
                suctionPressurePa = sopStep < 2 ? (escalatedToRed ? -110f : -280f) : -550f;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.25f : 0.78f;
                    _faultPlugActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultPlugActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultPlugActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.55f; _faultPlugActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void ClearAllFaultVisuals()
        {
            base.ClearAllFaultVisuals();
            _faultSparkActive = false;
            _faultWhiteLintActive = false;
            _faultPlugActive = false;
            isRunning = true;
            speedScale = 1.0f;
            beaterRpm = 780f;
            suctionPressurePa = -550f;
            wasteLintPct = 2.1f;
            SetFocusedParts(null);
            UpdateFaultObjects();
        }

        public override void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2)
        {
            c0 = !isRunning ? "打手 已刹停" : $"角钉 {beaterRpm:F0}r";
            col0 = !isRunning ? ColAmber : ColMint;

            bool badPress = suctionPressurePa > -380f;
            c1 = badPress ? $"风压 {suctionPressurePa:F0}Pa!" : $"风压 {suctionPressurePa:F0}Pa";
            col1 = badPress ? ColDanger : ColMint;

            bool badWaste = wasteLintPct > 3.5f;
            c2 = badWaste ? $"落白花 {wasteLintPct:F1}%!" : $"落棉 {wasteLintPct:F1}%";
            col2 = badWaste ? ColDanger : ColMint;
        }

        private static MachineTrainingProfile BuildProfile()
        {
            return new MachineTrainingProfile
            {
                stationIndex = 1,
                deviceName = "重杂除杂机",
                toolsTitle = "除杂机视角与剖视工具",
                overviewPivot = new Vector3(0.02f, 1.18f, 0.0f),
                overviewYaw = 158f,
                overviewPitch = 13f,
                overviewDist = 6.25f,
                structureStages = new[]
                {
                    new MachineStructureStage
                    {
                        shortName = "01 凝棉进料", title = "01 · 顶部凝棉器与进料落棉箱",
                        oneLine = "承接 ST-01 透明风道送来的含杂原棉束，经旋转网眼尘笼气棉分离后均匀喂入。",
                        inputMat = "ST-01 含杂棉束", action = "气棉分离 · 稳压降尘", outputMat = "均匀含杂棉流",
                        summary = "顶部法兰直连抓棉输棉风道，多孔不锈钢凝棉尘笼排出微尘气流并将棉束平稳落入分离腔。",
                        factorySafety = "• 巡检：观察顶部透明落棉口下棉均匀，防滤网糊死反吹\n• 红线：严禁运转中打开顶部凝棉器检视门\n• 风压：保持进风负压在 -450 ~ -650 Pa 区间",
                        partIds = new[] { "inlet_condenser" },
                        pivot = new Vector3(-1.25f, 1.92f, 0f), yaw = 160f, pitch = 11f, dist = 3.5f
                    },
                    new MachineStructureStage
                    {
                        shortName = "02 重杂分离", title = "02 · 透明重杂惯性分离器与沉降箱",
                        oneLine = "利用气流急转与重力惯性优先沉降石块、金属与湿棉团，严防硬物冲入高速打手区。",
                        inputMat = "含重杂棉束流", action = "惯性折弯 · 优先排重杂", outputMat = "无重杂原棉 + 金属石块",
                        summary = "棉流经折流挡板高速折弯，轻质棉纤维随气流上升，重质石块与金属因惯性坠入透明沉降箱。",
                        factorySafety = "• 防火红线：重杂箱是预防打手撞击起火的关键关口，每班必须清空\n• 观察：透过透明亚克力窗观察重杂落门开启顺畅\n• 异响：闻及金属撞击立即拍停排查沉降室",
                        partIds = new[] { "heavy_trash" },
                        pivot = new Vector3(-1.12f, 0.96f, 0f), yaw = 164f, pitch = 11f, dist = 3.1f
                    },
                    new MachineStructureStage
                    {
                        shortName = "03 角钉打手", title = "03 · 一级高速角钉开松打手",
                        oneLine = "高强度角钉滚筒温和打击进一步开松棉束，为二级豪猪除杂释放包裹籽壳。",
                        inputMat = "无重杂原棉束", action = "高速角钉 · 温和开松", outputMat = "松散开松小棉束",
                        summary = "一级角钉打手按螺旋排列打击棉束，遵循“早落少碎”原则减少对纤维的剧烈损伤。",
                        factorySafety = "• 红线：角钉滚筒高速旋转，严禁未断电完全静止时开罩清花\n• 巡检：倾听轴承运转声与打手室有无卡滞异响\n• 清洁：定期排查护板内壁挂花",
                        partIds = new[] { "primary_beater" },
                        pivot = new Vector3(-0.32f, 1.12f, 0f), yaw = 166f, pitch = 11f, dist = 3.1f
                    },
                    new MachineStructureStage
                    {
                        shortName = "04 豪猪尘棒", title = "04 · 二级豪猪打手与 16 根黄铜尘棒",
                        oneLine = "16 根可调黄铜尘棒精准控制排杂间隙，兼顾 65–78% 除杂率与极低落白花。",
                        inputMat = "开松小棉束", action = "离心打击 · 尘棒排籽壳", outputMat = "洁净棉束 + 籽壳落杂",
                        summary = "二级豪猪锯齿打手配合弧形排列的 16 根可调倾角黄铜尘棒，高效甩落棉籽壳与枝叶碎屑。",
                        factorySafety = "• 工艺：落杂箱若出现大量洁白好纤维（落白花），须报保全调校尘棒倾角\n• 红线：严禁运转中手伸入落杂箱或拧动尘棒调节手柄\n• 维护：防止尘棒间隙积花堵塞导致除杂率骤降",
                        partIds = new[] { "grid_bars" },
                        pivot = new Vector3(0.54f, 0.96f, 0f), yaw = 160f, pitch = 11f, dist = 3.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "05 异纤光电", title = "05 · 异纤光电剔除与出棉透明立管",
                        oneLine = "高亮青色光电相机实时检出丙纶丝等异纤并气喷剔除，洁净棉束直飞 ST-03 梳棉机。",
                        inputMat = "洁净棉束流", action = "光电识别 · 气喷剔异纤", outputMat = "洁净原棉 -> ST-03",
                        summary = "透明检测通道内配备高速线阵光电与压缩空气喷阀，精准吹除彩色丝线后经顶部法兰直供 ST-03。",
                        factorySafety = "• 洁净：定时擦拭光电镜头透明观察窗，防飞花遮挡引起误喷\n• 气压：确认剔除喷阀压缩空气气压稳定（≥ 0.6 MPa）\n• 衔接：通过顶部透明风道实时监控送往 ST-03 的棉流连续性",
                        partIds = new[] { "optical_sorter" },
                        pivot = new Vector3(1.26f, 1.56f, 0f), yaw = 148f, pitch = 12f, dist = 3.6f
                    },
                    new MachineStructureStage
                    {
                        shortName = "06 风机灯塔", title = "06 · 负压吸尘风机、HMI 与三色灯塔",
                        oneLine = "连续负压排尘风机保障机内微负压不飞花；HMI 与顶塔三色灯实时联动全线状态。",
                        inputMat = "滤尘负压与遥测", action = "负压排尘 · 状态联锁", outputMat = "安全受控除杂运行",
                        summary = "后置离心排尘风机持续抽吸落杂微尘，前端 HMI 实时监控转速、风压、落棉率与防火联锁。",
                        factorySafety = "• 启停顺序：先启滤尘负压风机，再启打手与上游供棉\n• 急停：遇金属火花或剧烈振动立刻拍下 HMI 红色急停钮\n• 看灯：绿=正常，黄=落棉/风压预警，红=报警停机",
                        partIds = new[] { "console_beacon" },
                        pivot = new Vector3(0.68f, 1.48f, 0f), yaw = 146f, pitch = 12f, dist = 4.2f
                    }
                },
                faultScenarios = new[]
                {
                    new MachineFaultScenario
                    {
                        tabLabel = "A. 重杂火花",
                        redTitle = "<color=#F87171>● 红灯火警 · 重杂金属螺母冲入打手室迸发火花</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯异响 · 重杂分离室检测到硬质金属撞击</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 金属异物已清出、火警联锁复位</color>",
                        initialPromptRed = "第 1 步：重杂打手区闪现橙色火花！立刻点击「停机断电」防止引燃机内棉流。",
                        initialPromptAmber = "黄灯异响前兆：立刻点击「停机断电」打开重杂箱清出金属异物。",
                        stepsRed = new[] { "1. 立即停机断电(LOTO)切断打手与吸尘风流", "2. 待完全静止后清空重杂沉降箱取出金属件", "3. 检视角钉无断齿并复位火星探测联锁", "4. 恢复高速运行验收三色灯复绿" },
                        stepsAmber = new[] { "1. 停机断电(LOTO)锁停打手室", "2. 清空重杂沉降室排尽石块金属", "3. 复位防火探测并低速试转", "4. 恢复正常除杂生产" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机断电", restartBtnLabel = "恢复开机", primaryBtnLabel = "清空重杂", secondaryBtnLabel = "复检复位",
                        violationPrimaryMsg = "高速角钉打手仍在运转！严禁带电打开重杂分离室，请先【停机断电】！",
                        violationSecondaryMsg = "尚未停机清出金属异物，严禁强行复位开机！",
                        step1Feedback = "✓ 已断电锁停！第 2 步：点击「清空重杂」取出分离室金属件。",
                        step2Feedback = "✓ 金属件已清出、火花熄灭！第 3 步：点击「复检复位」低速试转。",
                        step3Feedback = "✓ 打手运行平稳无异响！第 4 步：点击「恢复开机」恢复向 ST-03 供棉。",
                        resolvedFeedback = "✓ 工况 A 通关！重杂风险已清零，点击右侧进入工况 B。",
                        stopPartIds = new[] { "console_beacon" }, primaryPartIds = new[] { "heavy_trash", "primary_beater" }, secondaryPartIds = new[] { "primary_beater", "console_beacon" },
                        pivot = new Vector3(-0.72f, 1.05f, 0f), yaw = 162f, pitch = 12f, dist = 4.2f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "B. 尘棒落白花",
                        redTitle = "<color=#F87171>● 原料浪费报警 · 尘棒倾角失调大量落白花(9.4%)</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 落杂箱含纤率偏高(5.8%)</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 尘棒倾角校回、落棉率回归 2.1%</color>",
                        initialPromptRed = "第 1 步：底部落杂箱堆满洁白好纤维！请先点「巡检落杂」确认，再停机校调黄铜尘棒。",
                        initialPromptAmber = "黄灯预警：落杂中混入白花，请先点「巡检落杂」确认后再停机调校尘棒。",
                        stepsRed = new[] { "1. 巡检底部落杂箱确认大量白花流失", "2. 停机挂牌上锁(LOTO)待豪猪打手静止", "3. 校调 16 根黄铜尘棒倾角恢复标准间隙", "4. 恢复运转验看仅落黑籽壳不落白花" },
                        stepsAmber = new[] { "1. 巡检落杂箱确认含纤率升高", "2. 停机挂牌上锁(LOTO)锁定豪猪打手", "3. 微调黄铜尘棒倾角并清理落杂箱", "4. 恢复正常运转验看指标复绿" },
                        inspectFirst = true, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检落杂", secondaryBtnLabel = "校调尘棒",
                        violationPrimaryMsg = "请先执行落杂巡检确认异常。",
                        violationSecondaryMsg = "严禁在豪猪打手运转时拧动黄铜尘棒调节手柄！请先【停机上锁】！",
                        step1Feedback = "✓ 已确认大量好纤维流失！第 2 步：点击「停机上锁」锁停打手。",
                        step2Feedback = "✓ 豪猪打手已完全静止！第 3 步：点击「校调尘棒」校回标准倾角。",
                        step3Feedback = "✓ 尘棒倾角已校回、落棉率回归 2.1%！第 4 步：点击「恢复开机」验收。",
                        resolvedFeedback = "✓ 工况 B 通关！既保高除杂率又护住优质纤维，点击进入工况 C。",
                        stopPartIds = new[] { "console_beacon" }, primaryPartIds = new[] { "grid_bars" }, secondaryPartIds = new[] { "grid_bars" },
                        pivot = new Vector3(0.54f, 0.94f, 0f), yaw = 158f, pitch = 12f, dist = 4.2f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "C. 凝棉堵棉",
                        redTitle = "<color=#F87171>● 红灯反吹 · 滤尘负压不足(-110 Pa)顶部凝棉器堵棉</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 进料风压衰减(-280 Pa)棉团堆积</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 凝棉尘笼畅通、风压稳回 -550 Pa</color>",
                        initialPromptRed = "第 1 步：顶部凝棉箱已被棉团堵死！请先点「停机断电」再清理尘笼恢复吸风。",
                        initialPromptAmber = "黄灯风压预警：顶部凝棉器开始积棉，请先点「停机断电」及时清理尘笼。",
                        stepsRed = new[] { "1. 停机断电(LOTO)暂停上游输棉与打手", "2. 打开凝棉箱门清理堵塞棉团与滤网积尘", "3. 复位滤尘吸风确认风压稳回 -550 Pa", "4. 恢复开机畅通连接 ST-01 与 ST-03" },
                        stepsAmber = new[] { "1. 停机断电(LOTO)锁停除杂主机", "2. 清理凝棉尘笼表层积花", "3. 复测吸风负压达到 -550 Pa", "4. 恢复运转验看清梳联全线畅通" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机断电", restartBtnLabel = "恢复开机", primaryBtnLabel = "清理尘笼", secondaryBtnLabel = "复位风机",
                        violationPrimaryMsg = "未停机断电严禁打开旋转凝棉尘笼门清棉！请先点击【停机断电】！",
                        violationSecondaryMsg = "凝棉尘笼尚未清堵，直接启动风机仍会反吹！请先停机清笼！",
                        step1Feedback = "✓ 主机已锁停！第 2 步：点击「清理尘笼」清除堵塞棉团。",
                        step2Feedback = "✓ 尘笼已清空！第 3 步：点击「复位风机」建立 -550 Pa 负压。",
                        step3Feedback = "✓ 负压已稳定 -550 Pa！第 4 步：点击「恢复开机」验收通关。",
                        resolvedFeedback = "✓ 工况 C 通关！ST-02 全工况排障达标，点击进入上岗考核。",
                        stopPartIds = new[] { "console_beacon" }, primaryPartIds = new[] { "inlet_condenser" }, secondaryPartIds = new[] { "console_beacon", "inlet_condenser" },
                        pivot = new Vector3(-0.95f, 1.85f, 0f), yaw = 158f, pitch = 12f, dist = 4.6f
                    }
                },
                quizQuestions = new[]
                {
                    new MachineQuizQuestion
                    {
                        question = "第 1/5 题 清花除杂工序核心强调“早落少碎”原则的根本原因是？",
                        options = new[] { "A. 防止大杂质被打碎成难以清除的微尘籽屑并轧伤后道梳棉针布", "B. 提高原棉含水率", "C. 让所有棉纤维都掉进落杂箱" },
                        correctIndex = 0,
                        explanation = "棉籽壳与石块若未在除杂机尽早分离，被高速打手或梳棉针布击碎后会牢牢粘附于纤维形成疵点且损伤针布。",
                        focusPartId = "heavy_trash", pivot = new Vector3(-1.12f, 0.96f, 0f), yaw = 164f, pitch = 11f, dist = 3.4f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 2/5 题【安全红线】发现落杂箱大量落白花需要调校黄铜尘棒倾角时，必须遵守？",
                        options = new[] { "A. 趁运转中缓慢拧动尘棒以观察落棉变化", "B. 必须先停机挂牌上锁(LOTO)待豪猪打手完全静止后再由保全校调", "C. 直接用木棍堵住落杂箱出口" },
                        correctIndex = 1,
                        explanation = "豪猪打手转速近 800 r/min，运转中调校尘棒极易引发打手扫齿火花甚至绞伤事故，必须先停机上锁。",
                        focusPartId = "grid_bars", pivot = new Vector3(0.54f, 0.96f, 0f), yaw = 160f, pitch = 11f, dist = 3.4f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 3/5 题 除杂机入口处设置透明重杂惯性分离器的主要工作原理是？",
                        options = new[] { "A. 磁铁吸附所有棉花", "B. 利用气流急转与密度差，轻棉随气流上升、石块金属凭惯性沉降", "C. 高温熔化杂质" },
                        correctIndex = 1,
                        explanation = "重杂惯性分离器在进入任何旋转打手之前就凭密度与惯性把石块、铁屑沉降下来，是清花防火的第一道机械屏障。",
                        focusPartId = "heavy_trash", pivot = new Vector3(-1.12f, 1.05f, 0f), yaw = 160f, pitch = 11f, dist = 3.4f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 4/5 题 除杂机出口集成异纤光电分选模块的核心作用是？",
                        options = new[] { "A. 给原棉染色", "B. 在线识别丙纶丝、彩色化纤等有害异纤并高频气喷剔除", "C. 测定条筒重量" },
                        correctIndex = 1,
                        explanation = "化纤丝与丙纶丝在染色后会产生严重异纤疵布，清花出口光电分选可在开松态高效地将异纤气喷剔除。",
                        focusPartId = "optical_sorter", pivot = new Vector3(1.26f, 1.56f, 0f), yaw = 148f, pitch = 12f, dist = 3.6f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 5/5 题 除杂机正常开机操作顺序应遵循？",
                        options = new[] { "A. 先启滤尘负压风机，待负压稳定后再启打手与上游供棉", "B. 先喂满棉花再开风机", "C. 任意顺序均可" },
                        correctIndex = 0,
                        explanation = "必须先建立稳定负压气流再喂棉，否则原棉会在凝棉器与打手室瞬间堆积堵塞甚至反吹。",
                        focusPartId = "console_beacon", pivot = new Vector3(0.68f, 1.48f, 0f), yaw = 146f, pitch = 12f, dist = 4.2f
                    }
                }
            };
        }
    }
}
