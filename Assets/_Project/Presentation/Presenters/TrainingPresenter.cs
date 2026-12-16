using CNC.FactoryUpgrade;
using CNC.TrainAR;
using UnityEngine;

namespace CNC.DigitalTwin
{
    /// <summary>把界面命令转为课程操作，再将同一份结果传给设备、镜头和界面。</summary>
    internal sealed class TrainingPresenter
    {
        private readonly TrainingSessionController _session;
        private readonly ITrainingView _view;
        private readonly MachineInspectionController _inspection;
        private readonly IFactoryMachineUnit _unit;
        private TrainingProgress Progress => _session.Current;
        private MachineTrainingProfile Course => _unit.Profile;

        internal TrainingPresenter(TrainingSessionController session, ITrainingView view,
            MachineInspectionController inspection, IFactoryMachineUnit unit)
        {
            _session = session;
            _view = view;
            _inspection = inspection;
            _unit = unit;
        }

        /// <summary>按所选阶段恢复结构页或题号。重新进入排障时从该工况首步演示，已完成记录和违规次数保留。</summary>
        internal void Switch(TrainingModule module, bool instant)
        {
            _session.SelectModule(module);
            _view.ShowModule(module);
            if (module != TrainingModule.FaultOps)
            {
                _unit.ClearAllFaultVisuals();
                _unit.SpeedScale = 1f;
                _unit.IsRunning = true;
            }
            switch (module)
            {
                case TrainingModule.Structure: Visit(Progress.structIdx, instant); break;
                case TrainingModule.FaultOps: BeginFault(Progress.faultIdx, Progress.escalatedToRed, instant); break;
                case TrainingModule.Assessment: Question(Progress.quizIdx, instant); break;
            }
            _view.RefreshControls();
        }

        internal void Visit(int index, bool instant)
        {
            if (Progress.Module != TrainingModule.Structure) return;
            _session.Visit(Mathf.Clamp(index, 0, Course.structureStages.Length - 1));
            var step = Course.structureStages[Progress.structIdx];
            _unit.SetFocusedParts(step.partIds);
            _inspection.SetUnitCameraTarget(step.pivot, step.yaw, step.pitch, step.dist, instant);
            _view.RenderStructure();
        }

        internal void BeginFault(int index, bool red, bool instant)
        {
            if (Progress.Module != TrainingModule.FaultOps) _view.ShowModule(TrainingModule.FaultOps);
            _session.BeginFault(Mathf.Clamp(index, 0, Course.faultScenarios.Length - 1), red);
            var scenario = Course.faultScenarios[Progress.faultIdx];
            _unit.SetFocusedParts(null);
            _unit.ApplyFaultVisuals(Progress.faultIdx, red, 0, false);
            _inspection.SetUnitCameraTarget(scenario.pivot, scenario.yaw, scenario.pitch, scenario.dist, instant);
            _view.RenderFault(null);
        }

        internal void Act(FaultAction action)
        {
            if (Progress.Module != TrainingModule.FaultOps || Progress.faultResolved) return;
            int before = Progress.Step;
            string violation = _session.Act(action);
            // 无效操作只刷新提示，避免把正在运行的设备动画又初始化一次。
            if (Progress.Step != before)
                _unit.ApplyFaultVisuals(Progress.faultIdx, Progress.escalatedToRed, Progress.Step, Progress.faultResolved);
            _view.RenderFault(violation);
        }

        internal void Pick(string partId)
        {
            if (Progress.Module == TrainingModule.Structure)
            {
                int i = StructureLearningService.FindStage(Course.structureStages, partId);
                if (i >= 0) Visit(i, false);
            }
            else if (Progress.Module == TrainingModule.FaultOps)
            {
                var action = FaultScenarioEngine.Resolve(Progress, Course.faultScenarios[Progress.faultIdx], partId);
                if (action.HasValue) Act(action.Value);
            }
        }

        internal void Question(int index, bool instant)
        {
            if (Progress.Module != TrainingModule.Assessment) return;
            _session.SelectQuestion(Mathf.Clamp(index, 0, Course.quizQuestions.Length - 1));
            var q = Course.quizQuestions[Progress.quizIdx];
            _unit.SetFocusedParts(string.IsNullOrEmpty(q.focusPartId) ? null : new[] { q.focusPartId });
            _inspection.SetUnitCameraTarget(q.pivot, q.yaw, q.pitch, q.dist, instant);
            _view.RenderQuestion(false);
        }

        internal void Answer(int option)
        {
            if (Progress.Module != TrainingModule.Assessment) return;
            _session.Answer(option);
            _view.RenderQuestion(true);
        }
    }
}
