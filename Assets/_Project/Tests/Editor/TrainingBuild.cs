using System;
using System.IO;
using System.Linq;
using CNC.FactoryUpgrade;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CNC.DigitalTwin.Tests
{
    /// <summary>在独立批处理进程内验证构建场景和引用后打包。正式包不启用播放器回归代码。</summary>
    public static class TrainingBuild
    {
        public static void VerifyAndBuild()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("此入口需在独立批处理进程调用，以免覆盖编辑器内未保存的场景。");

            TrainingRuleTests.Run();
            var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (paths.Length != 2 || paths[0] != "Assets/Scenes/Play.unity" ||
                paths[1] != "Assets/Scenes/SampleScene.unity")
                throw new InvalidOperationException("启动场景或主场景顺序有误。");

            foreach (var path in paths)
            {
                var scene = EditorSceneManager.OpenScene(path);
                int missing = 0;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var child in root.GetComponentsInChildren<Transform>(true))
                        missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
                Debug.Log($"CNC 场景检查 {path} 缺失脚本 {missing}");
                if (missing != 0) throw new InvalidOperationException(path);
            }

            var manager = UnityEngine.Object.FindObjectOfType<FullLineMaterialFlowManager>();
            var training = UnityEngine.Object.FindObjectOfType<UnifiedSingleMachineHUD>();
            if (!training || !manager || manager.heroMachineUnits.Length != 9 || training.upgradedMachineUnits.Count != 9)
                throw new InvalidOperationException("主机注册数量错误。");
            for (int i = 0; i < 9; i++)
                if (!(manager.heroMachineUnits[i] is IFactoryMachineUnit unit) || unit.StationIndex != i ||
                    manager.heroMachineUnits[i] != training.upgradedMachineUnits[i])
                    throw new InvalidOperationException("工位与课程绑定不一致 " + i);
            Debug.Log("CNC 九个教学工位与物流主机引用一致");
            var output = Path.GetFullPath("Builds/Training/Windows/CNC.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var result = BuildPipeline.BuildPlayer(paths, output, BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log($"CNC 构建结果 {result.summary.result}，错误 {result.summary.totalErrors}，警告 {result.summary.totalWarnings}");
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows 打包失败。");
        }
    }
}
