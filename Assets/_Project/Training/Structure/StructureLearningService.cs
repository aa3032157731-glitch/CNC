using System;
using CNC.FactoryUpgrade;

namespace CNC.DigitalTwin
{
    /// <summary>按钮和部件点选共用同一套步骤索引。重复访问只移动焦点。</summary>
    internal static class StructureLearningService
    {
        internal static bool Visit(TrainingProgress progress, int index)
        {
            progress.structIdx = index;
            return progress.visitedStructs.Add(index);
        }

        internal static int FindStage(MachineStructureStage[] stages, string partId)
        {
            for (int i = 0; i < stages.Length; i++)
                if (stages[i].partIds != null && Array.IndexOf(stages[i].partIds, partId) >= 0)
                    return i;
            return -1;
        }
    }
}
