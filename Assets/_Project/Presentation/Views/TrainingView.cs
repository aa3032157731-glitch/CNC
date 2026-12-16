using System;
using CNC.TrainAR;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UIImage = UnityEngine.UI.Image;

namespace CNC.DigitalTwin
{
    /// <summary>渲染工艺步骤、故障反馈和成绩快照。通用面板只在详细设备不可用时启用。</summary>
    internal sealed class TrainingView : TrainingUIBuilder, ITrainingView
    {
        internal TrainingView(UnifiedSingleMachineHUD owner) : base(owner) { }

        internal bool RetryOpen => _retryDialog != null && _retryDialog.activeSelf;
        internal void SetRetry(bool visible)
        {
            if (_retryDialog != null) _retryDialog.SetActive(visible);
        }

        internal void SetVisible(bool visible)
        {
            SetRetry(false);
            SetDeviceInfoOpen(false);
            SetToolsOpen(false);
            SetDetailsOpen(false);
            if (_violationBannerGo != null) _violationBannerGo.SetActive(false);
            if (_hudRoot != null) _hudRoot.SetActive(visible);
            if (!visible) return;
            if (_bottomStackRt != null) _bottomStackRt.gameObject.SetActive(true);
            if (_foldLabel != null) _foldLabel.text = "收起操作";
            PopulateEncyclopediaForStation(ActiveStationIndex);
            RefreshToolsPopoverMode();
            if (!HasDetailedUnit) { _genericKeyPointIdx = 0; SwitchGenericStage(0); }
        }

        internal bool CloseTopPanel()
        {
            if (RetryOpen) SetRetry(false);
            else if (_deviceInfoOpen) SetDeviceInfoOpen(false);
            else if (_toolsOpen) SetToolsOpen(false);
            else return false;
            return true;
        }

        internal void Dispose()
        {
            void Release(UnityEngine.Object obj)
            {
                if (obj == null) return;
                if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
                else UnityEngine.Object.DestroyImmediate(obj);
            }
            Release(_hudRoot);
            Release(_crispRegularMat);
            Release(_crispBoldMat);
        }

        internal void Tick()
        {
            if (_doffBtnText != null && ActiveUnit.SupportsDoffAction)
                _doffBtnText.text = ActiveUnit.DoffButtonLabel;
        }

        public void RefreshControls()
        {
            RefreshTopDocks();
            RefreshToolsPopoverMode();
            RefreshUnitViewModeButtons();
            RebuildBottomLayout();
        }

        // 按需展开详情与工具
        public void SetDeviceInfoOpen(bool open)
        {
            _deviceInfoOpen = open;
            if (_deviceInfoPopover != null) _deviceInfoPopover.SetActive(open);
            RefreshDeviceNameButton();
        }

        public void ToggleDeviceInfo() => SetDeviceInfoOpen(!_deviceInfoOpen);

        public void SetDetailsOpen(bool open)
        {
            _detailsOpen = open;
            if (_detailsDrawerGo != null) _detailsDrawerGo.SetActive(open);

            string t1 = open ? "收起详情 -" : "查看详情 +";
            string t2 = open ? "收起工况 -" : "工况 / 详情 +";
            string t3 = open ? "收起剖析 -" : "剖析 / 成绩 +";
            string g2 = open ? "收起规格 -" : "参数 / 规格 +";
            string g3 = open ? "收起剖析 -" : "剖析 / 进度 +";

            if (_s1DetailBtnText != null) _s1DetailBtnText.text = t1;
            if (_s2DetailBtnText != null) _s2DetailBtnText.text = t2;
            if (_s3DetailBtnText != null) _s3DetailBtnText.text = t3;
            if (_g1DetailBtnText != null) _g1DetailBtnText.text = t1;
            if (_g2DetailBtnText != null) _g2DetailBtnText.text = g2;
            if (_g3DetailBtnText != null) _g3DetailBtnText.text = g3;
            RebuildBottomLayout();
        }

        public void ToggleDetails() => SetDetailsOpen(!_detailsOpen);

        public void SetToolsOpen(bool open)
        {
            _toolsOpen = open;
            if (_toolsPopover != null) _toolsPopover.SetActive(open);
            if (_toolsToggleBtnText != null)
            {
                if (HasDetailedUnit) _toolsToggleBtnText.text = open ? "收起工具 -" : "视角工具 +";
                else _toolsToggleBtnText.text = open ? "收起切换 -" : "工位 / 视角 +";
            }
        }

        public void ToggleTools() => SetToolsOpen(!_toolsOpen);

        private void RebuildBottomLayout()
        {
            if (_bottomStackRt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_bottomStackRt);
        }

        // 顶部操作区与设备百科
        private void RefreshDeviceNameButton()
        {
            if (ActiveStationIndex < 0 || ActiveStationIndex >= StationEncyclopediaCatalog.StationEncyclopedias.Length) return;
            var enc = StationEncyclopediaCatalog.StationEncyclopedias[ActiveStationIndex];
            if (_deviceNameBtnText != null)
                _deviceNameBtnText.text = _deviceInfoOpen ? $"{enc.buttonLabel} -" : $"{enc.buttonLabel} +";
            if (_deviceNameBtn != null)
            {
                var img = _deviceNameBtn.GetComponent<UIImage>();
                if (_deviceInfoOpen) SetCardSprite(img, Owner.spPillActiveSky, ColSky);
                else SetCardSprite(img, Owner.spPillIdle, ColIdleBtn);
            }
        }

        private void PopulateEncyclopediaForStation(int idx)
        {
            if (idx < 0 || idx >= StationEncyclopediaCatalog.StationEncyclopedias.Length) return;
            var e = StationEncyclopediaCatalog.StationEncyclopedias[idx];
            if (_encTitle != null) _encTitle.text = e.fullTitle;
            if (_encSec1Hdr != null) _encSec1Hdr.text = e.sec1Hdr;
            if (_encSec1Body != null) _encSec1Body.text = e.sec1Body;
            if (_encSec2Hdr != null) _encSec2Hdr.text = e.sec2Hdr;
            if (_encSec2Body != null) _encSec2Body.text = e.sec2Body;
            if (_encSec3Hdr != null) _encSec3Hdr.text = e.sec3Hdr;
            if (_encSec3Body != null) _encSec3Body.text = e.sec3Body;
            if (_encSec4Hdr != null) _encSec4Hdr.text = e.sec4Hdr;
            if (_encSec4Body != null) _encSec4Body.text = e.sec4Body;
            RefreshDeviceNameButton();
        }

        private void RefreshToolsPopoverMode()
        {
            bool detailed = HasDetailedUnit;
            if (_unitToolsBody != null) _unitToolsBody.SetActive(detailed);
            if (_genericToolsBody != null) _genericToolsBody.SetActive(!detailed);

            if (_toolsPopover != null)
            {
                var rt = _toolsPopover.GetComponent<RectTransform>();
                if (rt != null) rt.sizeDelta = detailed ? new Vector2(342, 314) : new Vector2(376, 304);
            }
            if (_toolsToggleBtnText != null)
                _toolsToggleBtnText.text = detailed ? (_toolsOpen ? "收起工具 -" : "视角工具 +") : (_toolsOpen ? "收起切换 -" : "工位 / 视角 +");

            if (detailed)
            {
                if (_unitToolsHeader != null) _unitToolsHeader.text = ActiveUnit.Profile.toolsTitle;
                if (_playBtnText != null) _playBtnText.text = ActiveUnit.IsRunning ? "暂停运转" : "继续运转";
                if (_doffBtn != null) _doffBtn.interactable = ActiveUnit.SupportsDoffAction;
                if (_doffBtnText != null) _doffBtnText.text = ActiveUnit.SupportsDoffAction ? ActiveUnit.DoffButtonLabel : "复位工况";
                if (_styleBtn != null) _styleBtn.interactable = ActiveUnit.SupportsStyleSwitch;
                if (_styleBtnText != null) _styleBtnText.text = ActiveUnit.StyleButtonLabel;

                int prevIdx = (ActiveStationIndex - 1 + 9) % 9;
                int nextIdx = (ActiveStationIndex + 1) % 9;
                if (_unitPrevStationTxt != null) _unitPrevStationTxt.text = $"← {StationEncyclopediaCatalog.StationShortLabels[prevIdx]}";
                if (_unitNextStationTxt != null) _unitNextStationTxt.text = $"{StationEncyclopediaCatalog.StationShortLabels[nextIdx]} →";
                RefreshUnitViewModeButtons();
            }
            else if (_stationJumpButtons != null)
            {
                for (int i = 0; i < _stationJumpButtons.Length; i++)
                    SetPillButtonStyle(_stationJumpButtons[i], i == ActiveStationIndex, false);
            }
        }

        private static readonly string[] DetailedLabels = { "1  结构", "2  排障", "3  考核" };
        private static readonly string[] BasicLabels = { "1  原理", "2  参数", "3  考核" };

        private void RefreshTopDocks()
        {
            RefreshDeviceNameButton();

            int stage = HasDetailedUnit ? (int)CurrentProg.Module : _genericStage;
            for (int i = 0; i < _stageButtons.Length; i++)
            {
                if (_stageButtons[i] == null) continue;
                _stageTitles[i].text = HasDetailedUnit ? DetailedLabels[i] : BasicLabels[i];
                SetPillButtonStyle(_stageButtons[i], i == stage, false);
            }

            if (_topStatusText != null && _topStatusBg != null)
            {
                if (HasDetailedUnit)
                {
                    int v = CurrentProg.safetyViolations;
                    if (v > 0)
                    {
                        _topStatusText.text = $"● 违章 {v} 次";
                        _topStatusText.color = ColWhite;
                        if (Owner.spPillActiveWhite != null) { _topStatusBg.sprite = Owner.spPillActiveWhite; _topStatusBg.type = UIImage.Type.Sliced; }
                        _topStatusBg.color = new Color(0.82f, 0.16f, 0.20f, 0.96f);
                    }
                    else
                    {
                        _topStatusText.text = "● 安全 0 违章";
                        _topStatusText.color = ColMint;
                        SetCardSprite(_topStatusBg, Owner.spPillIdle, ColIdleBtn);
                    }
                }
                else
                {
                    var sim = SimulationState.Instance;
                    bool active = sim == null || (sim.isRunning && ActiveStationIndex >= 0 && ActiveStationIndex < sim.stationRunning.Length && sim.stationRunning[ActiveStationIndex]);
                    if (active)
                    {
                        _topStatusText.text = "● 运行中";
                        _topStatusText.color = ColMint;
                        SetCardSprite(_topStatusBg, Owner.spPillGreen != null ? Owner.spPillGreen : Owner.spPillIdle, ColIdleBtn);
                    }
                    else
                    {
                        _topStatusText.text = "● 已停机";
                        _topStatusText.color = ColWhite;
                        if (Owner.spPillActiveWhite != null) { _topStatusBg.sprite = Owner.spPillActiveWhite; _topStatusBg.type = UIImage.Type.Sliced; }
                        _topStatusBg.color = new Color(0.76f, 0.18f, 0.22f, 0.94f);
                    }
                }
            }
        }

        protected override void OnTopStatusButtonClicked()
        {
            if (!Owner.IsActive || HasDetailedUnit) return;
            SimulationState.Instance?.ToggleStationRun(ActiveStationIndex);
            RefreshTopDocks();
            RefreshGenericTelemetryUi();
        }

        public void ShowModule(TrainingModule module)
        {
            SetDetailsOpen(false);
            if (_violationBannerGo != null) _violationBannerGo.SetActive(false);

            for (int i = 0; i < 3; i++)
            {
                if (_genStripRoots != null && _genStripRoots[i] != null) _genStripRoots[i].SetActive(false);
                if (_genDetailRoots != null && _genDetailRoots[i] != null) _genDetailRoots[i].SetActive(false);
                if (_unitStripRoots != null && _unitStripRoots[i] != null) _unitStripRoots[i].SetActive(i == (int)module);
                if (_unitDetailRoots != null && _unitDetailRoots[i] != null) _unitDetailRoots[i].SetActive(i == (int)module);
            }
        }

        public void RenderStructure()
        {
            var stages = ActiveUnit.Profile.structureStages;
            var prog = CurrentProg;
            var st = stages[prog.structIdx];

            if (_s1StripTitle != null) _s1StripTitle.text = st.title;
            if (_s1StripSubtitle != null) _s1StripSubtitle.text = st.oneLine;
            if (_s1DetailFlow != null) _s1DetailFlow.text = $"<color=#38BDF8>{st.inputMat}</color>  →  <b>{st.action}</b>  →  <color=#34D399>{st.outputMat}</color>";
            if (_s1DetailSummary != null) _s1DetailSummary.text = st.summary;
            if (_s1DetailSafety != null) _s1DetailSafety.text = st.factorySafety;

            bool isLast = prog.structIdx == stages.Length - 1;
            if (_s1NextBtnText != null) _s1NextBtnText.text = isLast ? "进入阶段 2：排障 →" : "下一工段 →";
            if (_s1NextBtn != null) SetPillButtonStyle(_s1NextBtn, !isLast, isLast);
            if (_s1PrevBtn != null) _s1PrevBtn.interactable = prog.structIdx > 0;

            if (_s1StepChips != null)
            {
                for (int i = 0; i < _s1StepChips.Length; i++)
                {
                    bool vis = i < stages.Length;
                    _s1StepChips[i].gameObject.SetActive(vis);
                    if (!vis) continue;
                    if (_s1StepChipTexts[i] != null) _s1StepChipTexts[i].text = stages[i].shortName;
                    SetPillButtonStyle(_s1StepChips[i], i == prog.structIdx, prog.visitedStructs.Contains(i));
                }
            }

        }

        protected override void OnUnitStructureNext()
        {
            if (!HasDetailedUnit) return;
            var prog = CurrentProg;
            if (prog.structIdx < ActiveUnit.Profile.structureStages.Length - 1)
                Owner.SelectUnitStructureStage(prog.structIdx + 1, false);
            else
                Owner.SwitchUnitModule(TrainingModule.FaultOps, false);
        }


        public void RenderFault(string violation)
        {
            if (_violationBannerGo != null)
            {
                _violationBannerGo.SetActive(violation != null);
                if (violation != null)
                    _violationBannerText.text = $"<b>【安全红线违章 · 第 {CurrentProg.SafetyViolations} 次】</b>{violation}";
            }
            RefreshTopDocks();
            RefreshUnitFaultUi();
            RebuildBottomLayout();
        }

        protected override void OnFaultAdvanceClicked()
        {
            if (!HasDetailedUnit) return;
            var prog = CurrentProg;
            var scenarios = ActiveUnit.Profile.faultScenarios;
            if (prog.faultIdx < scenarios.Length - 1)
            {
                int nextIdx = prog.faultIdx + 1;
                bool startRed = !scenarios[nextIdx].amberShortcutSecondary;
                Owner.StartUnitFault(nextIdx, startRed, false);
            }
            else
            {
                Owner.SwitchUnitModule(TrainingModule.Assessment, false);
            }
        }

        private void RefreshUnitFaultUi()
        {
            if (!HasDetailedUnit || _s2StripTitle == null) return;
            var prog = CurrentProg;
            var scenarios = ActiveUnit.Profile.faultScenarios;
            var sc = scenarios[prog.faultIdx];

            ActiveUnit.GetHmiChips(prog.faultIdx, prog.escalatedToRed, prog.faultResolved,
                out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2);
            if (_s2Mon0 != null) { _s2Mon0.text = c0; _s2Mon0.color = col0; }
            if (_s2Mon1 != null) { _s2Mon1.text = c1; _s2Mon1.color = col1; }
            if (_s2Mon2 != null) { _s2Mon2.text = c2; _s2Mon2.color = col2; }

            if (_s2ScenarioBtns != null)
            {
                for (int i = 0; i < _s2ScenarioBtns.Length && i < scenarios.Length; i++)
                {
                    if (_s2ScenarioTexts[i] != null) _s2ScenarioTexts[i].text = scenarios[i].tabLabel;
                    SetPillButtonStyle(_s2ScenarioBtns[i], i == prog.faultIdx, prog.passedFaults.Contains(i));
                }
            }
            SetPillButtonStyle(_s2PrecursorBtn, !prog.escalatedToRed, false);
            SetPillButtonStyle(_s2AlarmBtn, prog.escalatedToRed, false);

            _s2StripTitle.text = prog.faultResolved ? sc.resolvedTitle : (prog.escalatedToRed ? sc.redTitle : sc.amberTitle);
            _s2StopText.text = (prog.faultSopStep >= 3 && !sc.amberShortcutSecondary) ? sc.restartBtnLabel : sc.stopBtnLabel;
            _s2ClearText.text = sc.primaryBtnLabel;
            _s2RecoverText.text = sc.secondaryBtnLabel;

            if (prog.faultIdx == 0) _s2AdvanceText.text = prog.faultResolved ? "下工况 B →" : "跳至 B →";
            else if (prog.faultIdx == 1) _s2AdvanceText.text = prog.faultResolved ? "下工况 C →" : "跳至 C →";
            else _s2AdvanceText.text = "进入考核 →";

            _s2StripPrompt.text = prog.faultFeedback;
            if (_s2DetailFeedback != null) _s2DetailFeedback.text = $"排障进度：{prog.passedFaults.Count}/{scenarios.Length} 工况  ·  安全违章：{prog.safetyViolations} 次";

            string[] steps = prog.escalatedToRed ? sc.stepsRed : sc.stepsAmber;
            if (_s2StepTexts != null && steps != null)
            {
                for (int i = 0; i < _s2StepTexts.Length; i++)
                {
                    bool done = prog.faultResolved || i < prog.faultSopStep;
                    bool curr = !prog.faultResolved && i == prog.faultSopStep;
                    string icon = done ? "<color=#34D399>✓</color> " : (curr ? "<color=#38BDF8>▶</color> " : "○ ");
                    _s2StepTexts[i].text = icon + (i < steps.Length ? steps[i] : "");
                    _s2StepTexts[i].color = done ? ColMint : (curr ? ColWhite : ColSub);
                }
            }

            SetPillButtonStyle(_s2StopBtn, prog.lastWasViolation || (prog.faultSopStep >= 3 && !prog.faultResolved && !sc.amberShortcutSecondary), false);
            SetPillButtonStyle(_s2ClearBtn, false, false);
            SetPillButtonStyle(_s2RecoverBtn, sc.amberShortcutSecondary && !prog.escalatedToRed && !prog.faultResolved, false);
            SetPillButtonStyle(_s2AdvanceBtn, false, prog.faultResolved);
        }


        public void RenderQuestion(bool revealAnswer)
        {
            var qs = ActiveUnit.Profile.quizQuestions;
            var prog = CurrentProg;
            var q = qs[prog.quizIdx];

            if (_s3StripQuestion != null) _s3StripQuestion.text = q.question;
            bool answered = prog.quizAnswers.TryGetValue(prog.quizIdx, out int chosen);

            for (int i = 0; i < 3; i++)
            {
                _s3OptTexts[i].text = q.options[i];
                if (!answered) SetPillButtonStyle(_s3OptBtns[i], false, false);
                else if (i == q.correctIndex) SetQuizOptionColor(_s3OptBtns[i], Owner.spPillGreen, new Color(0.10f, 0.50f, 0.36f, 0.94f));
                else if (i == chosen) SetQuizOptionColor(_s3OptBtns[i], Owner.spPillDanger, new Color(0.62f, 0.18f, 0.22f, 0.94f));
                else SetPillButtonStyle(_s3OptBtns[i], false, false);
            }

            if (_s3DetailExplain != null)
            {
                if (!answered) _s3DetailExplain.text = "<color=#94A3B8>请结合上方 3D 聚焦部位直接点击下方 A / B / C 作答。</color>";
                else if (chosen == q.correctIndex) _s3DetailExplain.text = $"<color=#34D399>✓ 回答正确！</color>{q.explanation}";
                else _s3DetailExplain.text = $"<color=#F87171>× 回答有误（正确：{q.options[q.correctIndex].Substring(0, 1)}）</color>{q.explanation}";
            }

            int nextSt = (ActiveStationIndex + 1) % 9;
            if (_s3NextBtnText != null) _s3NextBtnText.text = prog.quizIdx == qs.Length - 1 ? $"下一工位 ST-{nextSt + 1:00} →" : "下一题 →";

            UpdateUnitScorecard();
            if (revealAnswer) SetDetailsOpen(true);
        }

        protected override void OnUnitQuizNext()
        {
            if (!HasDetailedUnit) return;
            var prog = CurrentProg;
            if (prog.quizIdx < ActiveUnit.Profile.quizQuestions.Length - 1)
            {
                SetDetailsOpen(false);
                Owner.SelectUnitQuiz(prog.quizIdx + 1, false);
            }
            else
            {
                Owner.JumpToStation((ActiveStationIndex + 1) % 9);
            }
        }


        // 分数由会话在内容变化时计算。重复打开详情只展示快照。
        private void UpdateUnitScorecard()
        {
            var score = CurrentProg.Result;
            string gate = score.Violations > 0
                ? $"<color=#F87171>未通过 · 本轮安全违章 {score.Violations} 次，请重新实训</color>"
                : score.Passed
                    ? "<color=#34D399>实训达标 · 安全 0 违章</color>"
                    : "<color=#FBBF24>尚未达标 · 需 ≥80 分且安全 0 违章</color>";
            if (_s3DetailScore != null)
                _s3DetailScore.text = $"结构 {score.Structure}/25 · 排障 {score.Faults}/45 · 考核 {score.Quiz}/30 · 合计 {score.Total}/100\n{gate}";
        }

        private void RefreshUnitViewModeButtons()
        {
            if (_viewModeButtons == null || !HasDetailedUnit) return;
            for (int i = 0; i < _viewModeButtons.Length; i++)
                SetPillButtonStyle(_viewModeButtons[i], i == (int)ActiveUnit.CurrentViewMode, false);
        }

        // 缺少详细模型或课程时使用基础工艺卡片
        private StationInfo GetCurrentStationInfo()
        {
            var sim = SimulationState.Instance;
            var list = sim != null ? sim.Stations : WorkshopCatalog.CreateDefaultStations();
            int idx = Mathf.Clamp(ActiveStationIndex, 0, list.Count - 1);
            return list[idx];
        }

        public void SwitchGenericStage(int stageIdx)
        {
            _genericStage = Mathf.Clamp(stageIdx, 0, 2);
            SetDetailsOpen(false);
            if (_violationBannerGo != null) _violationBannerGo.SetActive(false);

            for (int i = 0; i < 3; i++)
            {
                if (_unitStripRoots != null && _unitStripRoots[i] != null) _unitStripRoots[i].SetActive(false);
                if (_unitDetailRoots != null && _unitDetailRoots[i] != null) _unitDetailRoots[i].SetActive(false);
                if (_genStripRoots != null && _genStripRoots[i] != null) _genStripRoots[i].SetActive(i == _genericStage);
                if (_genDetailRoots != null && _genDetailRoots[i] != null) _genDetailRoots[i].SetActive(i == _genericStage);
            }

            if (_genericStage == 0) SelectGenericKeyPoint(_genericKeyPointIdx);
            else if (_genericStage == 1) RefreshGenericTelemetryUi();
            else RefreshGenericQuizUi();

            RefreshTopDocks();
            RebuildBottomLayout();
        }

        public void SelectGenericKeyPoint(int ptIdx)
        {
            var st = GetCurrentStationInfo();
            int count = (st.teachingKeyPoints != null && st.teachingKeyPoints.Length > 0) ? st.teachingKeyPoints.Length : 1;
            _genericKeyPointIdx = Mathf.Clamp(ptIdx, 0, count - 1);

            string raw = (st.teachingKeyPoints != null && _genericKeyPointIdx < st.teachingKeyPoints.Length)
                ? st.teachingKeyPoints[_genericKeyPointIdx] : st.processSummary;
            string clean = StripLeadingNumber(raw);
            string head = $"0{_genericKeyPointIdx + 1} · {st.shortName}工艺要点";
            string body = clean;
            int colon = clean.IndexOf('：');
            if (colon > 0 && colon < 14) { head = $"0{_genericKeyPointIdx + 1} · {clean.Substring(0, colon)}"; body = clean.Substring(colon + 1).Trim(); }

            if (_g1StripTitle != null) _g1StripTitle.text = head;
            if (_g1StripSubtitle != null) _g1StripSubtitle.text = body;
            if (_g1DetailFlow != null) _g1DetailFlow.text = $"<color=#38BDF8>{st.inputMaterialName}</color>  →  <b>{st.processActionLabel}</b>  →  <color=#34D399>{st.outputMaterialName}</color>";
            if (_g1DetailGoal != null) _g1DetailGoal.text = $"<color=#7DD3FC>学习目标：</color>{st.teachingGoal}";
            if (_g1DetailSummary != null) _g1DetailSummary.text = st.processSummary;

            bool isLast = _genericKeyPointIdx == count - 1;
            if (_g1NextBtnText != null) _g1NextBtnText.text = isLast ? "进入阶段 2：实时参数 →" : "下一要点 →";
            if (_g1NextBtn != null) SetPillButtonStyle(_g1NextBtn, !isLast, isLast);
            if (_g1PrevBtn != null) _g1PrevBtn.interactable = _genericKeyPointIdx > 0;

            if (_g1PointChips != null)
            {
                for (int i = 0; i < _g1PointChips.Length; i++)
                {
                    bool visible = i < count;
                    _g1PointChips[i].gameObject.SetActive(visible);
                    if (!visible) continue;
                    string chipRaw = StripLeadingNumber(st.teachingKeyPoints[i]);
                    int c = chipRaw.IndexOf('：');
                    string chipTitle = (c > 0 && c < 12) ? $"0{i + 1} {chipRaw.Substring(0, c)}" : $"0{i + 1} 核心要点";
                    var lbl = _g1PointChips[i].GetComponentInChildren<TextMeshProUGUI>();
                    if (lbl != null) lbl.text = chipTitle;
                    SetPillButtonStyle(_g1PointChips[i], i == _genericKeyPointIdx, i < _genericKeyPointIdx);
                }
            }
        }

        protected override void OnGenericPointNext()
        {
            var st = GetCurrentStationInfo();
            int count = (st.teachingKeyPoints != null && st.teachingKeyPoints.Length > 0) ? st.teachingKeyPoints.Length : 1;
            if (_genericKeyPointIdx < count - 1) SelectGenericKeyPoint(_genericKeyPointIdx + 1);
            else SwitchGenericStage(1);
        }

        private void RefreshGenericTelemetryUi()
        {
            if (ActiveStationIndex < 0 || HasDetailedUnit) return;
            var st = GetCurrentStationInfo();
            var sim = SimulationState.Instance;

            float rpm = st.nominalRpm, tempC = st.nominalTempC, powerKw = st.nominalPowerKw, loadPct = st.nominalLoadPct;
            bool running = true;
            if (sim != null)
            {
                sim.GetLiveTelemetry(ActiveStationIndex, out rpm, out tempC, out powerKw, out loadPct);
                running = sim.isRunning && sim.stationRunning[ActiveStationIndex];
            }

            if (_g2StripTitle != null)
                _g2StripTitle.text = running ? $"<color=#34D399>● 在线运行</color> · {st.code} {st.name}" : $"<color=#F87171>● 已远程停机</color> · {st.code} {st.name}";
            if (_g2StripTelemetry != null)
                _g2StripTelemetry.text = $"工作转速 <color=#38BDF8>{rpm:N0} r/min</color>   |   电机温度 <color=#FBBF24>{tempC:F1} °C</color>   |   负荷 <color=#34D399>{loadPct:F0}% ({powerKw:F1} kW)</color>";

            if (_g2ToggleRunText != null) _g2ToggleRunText.text = running ? "远程停机" : "远程启动";
            if (_g2ToggleRunBtn != null) SetPillButtonStyle(_g2ToggleRunBtn, !running, running);

            if (_g2RpmVal != null) _g2RpmVal.text = $"{rpm:N0} r/min";
            if (_g2RpmBar != null) _g2RpmBar.fillAmount = Mathf.Clamp01(rpm / Mathf.Max(1f, st.nominalRpm * 1.35f));
            if (_g2TempVal != null) _g2TempVal.text = $"{tempC:F1} °C";
            if (_g2TempBar != null) _g2TempBar.fillAmount = Mathf.Clamp01(tempC / 75f);
            if (_g2LoadVal != null) _g2LoadVal.text = $"{loadPct:F0}% · {powerKw:F1} kW";
            if (_g2LoadBar != null) _g2LoadBar.fillAmount = Mathf.Clamp01(loadPct / 100f);

            if (_g2SpecsText != null && st.specs != null)
            {
                _sb.Clear();
                int lim = Mathf.Min(st.specs.Length, 5);
                for (int i = 0; i < lim; i++)
                {
                    var sp = st.specs[i];
                    _sb.Append("<color=#94A3B8>").Append(sp.label).Append("：</color><color=#FFFFFF>").Append(sp.value).Append("</color>");
                    if (!string.IsNullOrEmpty(sp.unit)) _sb.Append(" <color=#7DD3FC>").Append(sp.unit).Append("</color>");
                    if (i < lim - 1) _sb.Append('\n');
                }
                _g2SpecsText.text = _sb.ToString();
            }
        }

        private void RefreshGenericQuizUi()
        {
            if (ActiveStationIndex < 0 || HasDetailedUnit) return;
            var st = GetCurrentStationInfo();
            if (st.quiz == null) return;

            if (_g3StripQuestion != null) _g3StripQuestion.text = $"[{st.code} 随堂考核] {st.quiz.question}";
            bool answered = _genericQuizAnswers.TryGetValue(ActiveStationIndex, out int chosen);

            for (int i = 0; i < 3; i++)
            {
                if (st.quiz.options != null && i < st.quiz.options.Length) _g3OptTexts[i].text = st.quiz.options[i];
                if (!answered) SetPillButtonStyle(_g3OptBtns[i], false, false);
                else if (i == st.quiz.correctIndex) SetQuizOptionColor(_g3OptBtns[i], Owner.spPillGreen, new Color(0.10f, 0.50f, 0.36f, 0.94f));
                else if (i == chosen) SetQuizOptionColor(_g3OptBtns[i], Owner.spPillDanger, new Color(0.62f, 0.18f, 0.22f, 0.94f));
                else SetPillButtonStyle(_g3OptBtns[i], false, false);
            }

            if (_g3DetailExplain != null)
            {
                if (!answered) _g3DetailExplain.text = "<color=#94A3B8>请直接点击下方 A / B / C 选项作答，通过后自动点亮本工位学习徽章。</color>";
                else if (chosen == st.quiz.correctIndex) _g3DetailExplain.text = $"<color=#34D399>✓ 回答正确！</color>{st.quiz.explanation}";
                else _g3DetailExplain.text = $"<color=#F87171>× 回答有误（正确选项为 {(char)('A' + st.quiz.correctIndex)}）</color>{st.quiz.explanation}";
            }

            var sim = SimulationState.Instance;
            int learned = sim != null ? sim.GetLearnedCount() : 1;
            int passed = sim != null ? sim.GetQuizPassedCount() : (answered && chosen == st.quiz.correctIndex ? 1 : 0);
            if (_g3DetailProgress != null)
                _g3DetailProgress.text = $"全厂 9 大工段实训进度\n已探索工位：{learned} / 9   ·   考核通过：{passed} / 9\n<color=#7DD3FC>点击右侧按钮可顺畅前往下一纺纱工序</color>";

            int nextIdx = (ActiveStationIndex + 1) % 9;
            if (_g3NextBtnText != null) _g3NextBtnText.text = $"下一工位 ST-{nextIdx + 1:00} →";
        }

        public void SubmitGenericQuizChoice(int optIdx)
        {
            if (ActiveStationIndex < 0 || HasDetailedUnit) return;
            _genericQuizAnswers[ActiveStationIndex] = optIdx;
            var st = GetCurrentStationInfo();
            if (st.quiz != null) SimulationState.Instance?.SetTrainingOutcome(ActiveStationIndex, true, optIdx == st.quiz.correctIndex);
            RefreshGenericQuizUi();
            SetDetailsOpen(true);
        }

        internal void HandleTelemetryTick() { if (Owner.IsActive && !HasDetailedUnit) RefreshGenericTelemetryUi(); }
        internal void HandleSimulationChanged() { if (!Owner.IsActive) return; RefreshTopDocks(); if (!HasDetailedUnit) RefreshGenericTelemetryUi(); }

        private static string StripLeadingNumber(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            if (raw.Length > 3 && char.IsDigit(raw[0]) && raw[1] == '.') return raw.Substring(2).Trim();
            return raw.Trim();
        }
    }
}
