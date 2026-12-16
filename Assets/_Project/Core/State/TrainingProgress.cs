using System.Collections.Generic;
using CNC.TrainAR;

namespace CNC.DigitalTwin
{
    /// <summary>一个工位在本轮实训中的状态。离开工位保留进度，确认重练后移除整个对象。</summary>
    public sealed class TrainingProgress
    {
        internal TrainingModule activeModule = TrainingModule.Structure;
        internal int structIdx, faultIdx, quizIdx, faultSopStep, safetyViolations;
        internal bool escalatedToRed = true;
        internal bool faultStopped, faultResolved, lastWasViolation;
        internal string faultFeedback = "";
        internal readonly HashSet<int> visitedStructs = new HashSet<int>();
        internal readonly HashSet<int> passedFaults = new HashSet<int>();
        internal readonly Dictionary<int, int> quizAnswers = new Dictionary<int, int>();

        public TrainingModule Module => activeModule;
        public int SafetyViolations => safetyViolations;
        public int Step => faultSopStep;
        public int VisitedCount => visitedStructs.Count;
        public int CompletedFaultCount => passedFaults.Count;
        public int AnsweredCount => quizAnswers.Count;
        public AssessmentResult Result { get; internal set; }
    }
}
