using CNC.DigitalTwin;
using CNC.FactoryUpgrade.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CNC.EditorTools
{
    /// <summary>在编辑器中更新工业界面及后纺细节。会重新打开并保存场景，执行前先保存手工修改。</summary>
    public static class IndustrialUpgrade
    {
        public static void RefreshWarehouse()
        {
            // 复用现有预制体 GUID 和实训引用，仅撤回旧演示动画写入的关节姿态。
            ST09_VisionWarehouseBuilder.BuildPrefab();
            var unit=Object.FindObjectOfType<CNC.FactoryUpgrade.ST09_VisionWarehouseAnimator>(true);
            if (!unit) return;
            foreach (var axis in new[]{unit.robotJ1Turret,unit.robotJ2Shoulder,unit.robotJ3Elbow,
                unit.robotJ5Wrist,unit.craneMastTravelZ,unit.craneLiftCarriageY,unit.craneShuttleForkX})
            {
                if (!axis || !PrefabUtility.IsPartOfPrefabInstance(axis)) continue;
                var serialized=new SerializedObject(axis);
                foreach (var prop in new[]{"m_LocalRotation","m_LocalPosition"})
                    PrefabUtility.RevertPropertyOverride(serialized.FindProperty(prop),UnityEditor.InteractionMode.AutomatedAction);
            }
        }

        [MenuItem("CNC Optimize/Refresh industrial UI and ST06-ST09 details")]
        public static void Refresh()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var launch=EditorSceneManager.OpenScene("Assets/Scenes/Play.unity");
            IndustrialConsoleBuilder.Launch(Object.FindObjectOfType<StartScreenController>(true));
            EditorSceneManager.MarkSceneDirty(launch);
            EditorSceneManager.SaveScene(launch);
            var factory=EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            ST06_RovingFrameBuilder.RefreshThreeBays();
            RingBayBuilder.RefreshThreeBays();
            RefreshWarehouse();
            IndustrialDetails.Apply();
            IndustrialConsoleBuilder.Factory(Object.FindObjectOfType<DigitalTwinHUD>(true));
            EditorSceneManager.MarkSceneDirty(factory);
            EditorSceneManager.SaveScene(factory);
            AssetDatabase.SaveAssets();
        }
    }
}
