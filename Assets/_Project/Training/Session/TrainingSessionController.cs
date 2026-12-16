using System;
using System.Collections.Generic;
using CNC.FactoryUpgrade;
using CNC.TrainAR;

namespace CNC.DigitalTwin
{
    /// <summary>每个车间场景一个会话。工位索引从零开始，切换设备不覆盖其他工位的记录。</summary>
    public sealed class TrainingSessionController
    {
        private readonly Dictionary<int, TrainingProgress> _records = new Dictionary<int, TrainingProgress>();
        private MachineTrainingProfile _profile;
        public int Station { get; private set; } = -1;
        public TrainingProgress Current { get; private set; }
        public event Action<TrainingChanged> Changed;

        public TrainingProgress GetProgress(int station) =>
            _records.TryGetValue(station, out var p) ? p : null;

        /// <summary>只由显式进入实训的操作调用。空课程表示旧场景的单题模式。</summary>
        public void Enter(int station, MachineTrainingProfile profile)
        {
            if (station < 0) throw new ArgumentOutOfRangeException(nameof(station));
            _profile = profile;
            Station = station;
            Current = GetProgress(station);
            if (Current == null)
            {
                Current = new TrainingProgress();
                _records.Add(station, Current);
                Publish();
            }
        }

        public void Leave()
        {
            Station = -1;
            Current = null;
            _profile = null;
        }

        /// <summary>确认重练后调用。先删除当前记录，再通知总览，避免订阅者读到上一轮成绩。</summary>
        public void ResetCurrent()
        {
            if (Current == null) return;
            int station = Station;
            _records.Remove(station);
            Leave();
            Changed?.Invoke(new TrainingChanged(station, false, false));
        }

        internal void SelectModule(TrainingModule module) => Current.activeModule = module;

        public void Visit(int index)
        {
            if (_profile == null || index < 0 || index >= _profile.structureStages.Length) return;
            if (StructureLearningService.Visit(Current, index)) Publish();
        }

        public void BeginFault(int index, bool red)
        {
            if (_profile == null || index < 0 || index >= _profile.faultScenarios.Length) return;
            Current.activeModule = TrainingModule.FaultOps;
            FaultScenarioEngine.Begin(Current, _profile.faultScenarios[index], index, red);
        }

        public string Act(FaultAction action)
        {
            if (_profile == null || Current.activeModule != TrainingModule.FaultOps || Current.faultResolved) return null;
            string violation = FaultScenarioEngine.Apply(Current, _profile.faultScenarios[Current.faultIdx], action);
            if (violation != null || Current.faultResolved) Publish();
            return violation;
        }

        public void SelectQuestion(int index)
        {
            if (_profile == null || index < 0 || index >= _profile.quizQuestions.Length) return;
            Current.quizIdx = index;
        }

        /// <summary>记录当前题从零开始的选项索引。修改选择会覆盖旧答案并立即重算，重复选择不触发事件。</summary>
        public void Answer(int option)
        {
            if (_profile == null || option < 0 || option >= _profile.quizQuestions[Current.quizIdx].options.Length) return;
            if (Current.quizAnswers.TryGetValue(Current.quizIdx, out int old) && old == option) return;
            Current.quizAnswers[Current.quizIdx] = option;
            Publish();
        }

        // 先生成成绩快照，再同步通知订阅者。界面开合不经过此路径。
        private void Publish()
        {
            if (_profile != null) Current.Result = AssessmentEngine.Evaluate(Current, _profile);
            Changed?.Invoke(new TrainingChanged(Station, true, Current.Result.Passed));
        }
    }
}
