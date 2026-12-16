using CNC.TrainAR;

namespace CNC.DigitalTwin
{
    /// <summary>教学展示契约。刷新只读取进度，不提交答案或变更分数。</summary>
    internal interface ITrainingView
    {
        void ShowModule(TrainingModule module);
        void RenderStructure();
        void RenderFault(string violation);
        void RenderQuestion(bool revealAnswer);
        void RefreshControls();
    }
}
