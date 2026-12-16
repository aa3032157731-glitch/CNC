using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>核查后纺设备与车间门洞的空间分布，辅助路线标定。</summary>
    public static class Milestone3_SpatialProbe
    {
        private const string OutPath = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\scratch\m3_postspinning_probe.txt";

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            var sb = new StringBuilder();
            sb.AppendLine("=== MILESTONE 3 POST-SPINNING & WORKSHOP 2 SPATIAL PROBE ===");

            var scene = EditorSceneManager.GetActiveScene();
            sb.AppendLine("\n--- HALL 1 WEST / POST-SPINNING (X < 35, Z: 0..320) & CORRIDOR / WORKSHOP 2 (Z >= 250) ---");
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.activeInHierarchy) continue;
                var mrs = root.GetComponentsInChildren<Renderer>(false);
                if (mrs.Length == 0) continue;
                Bounds b = mrs[0].bounds;
                for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);

                bool inWestOrHall2 = (b.min.x < 35f && b.max.z >= 0f) || (b.max.z >= 250f);
                if (!inWestOrHall2) continue;

                sb.AppendLine($"  OBJ '{root.name}' pos={root.transform.position} rot={root.transform.eulerAngles} scale={root.transform.localScale} mrs={mrs.Length}");
                sb.AppendLine($"      center={b.center} size={b.size} min={b.min} max={b.max}");

                if (root.name.Contains("洗砂") || root.name.Contains("牢筒") || root.name.Contains("检测") ||
                    root.name.Contains("立体") || root.name.Contains("Building") || root.name.Contains("Inspection") ||
                    root.name.Contains("agv") || root.name.Contains("门") || root.name.Contains("坡") || root.name.Contains("路"))
                {
                    for (int c = 0; c < Mathf.Min(root.transform.childCount, 24); c++)
                    {
                        var ch = root.transform.GetChild(c);
                        var cmrs = ch.GetComponentsInChildren<Renderer>(false);
                        if (cmrs.Length == 0) continue;
                        Bounds cb = cmrs[0].bounds;
                        for (int j = 1; j < cmrs.Length; j++) cb.Encapsulate(cmrs[j].bounds);
                        sb.AppendLine($"      CHILD '{ch.name}' pos={ch.position} center={cb.center} size={cb.size} min={cb.min} max={cb.max}");
                    }
                }
            }

            sb.AppendLine("\n--- BEACON / INTERACT / MARKER FOR ST-07, ST-08, ST-09 ---");
            foreach (var tr in Object.FindObjectsOfType<Transform>(true))
            {
                string n = tr.name;
                if ((n.StartsWith("Beacon_ST-0") || n.StartsWith("Interact_ST-0") || n.StartsWith("Marker_ST-0")) &&
                    (n.Contains("07") || n.Contains("08") || n.Contains("09")))
                {
                    var bc = tr.GetComponent<BoxCollider>();
                    string colInfo = bc != null ? $" boxSize={bc.size}" : "";
                    sb.AppendLine($"  '{n}' active={tr.gameObject.activeInHierarchy} pos={tr.position}{colInfo}");
                }
            }

            // 检查已有车辆与仓储脚本的挂载情况
            sb.AppendLine("\n--- EXISTING RUNTIME MONOBEHAVIOURS ON AGV / INSPECTION / WAREHOUSE ---");
            foreach (var mb in Object.FindObjectsOfType<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                string tn = mb.GetType().Name;
                if (tn.Contains("Agv") || tn.Contains("AGV") || tn.Contains("Warehouse") || tn.Contains("Inspect") || tn.Contains("Arm") || tn.Contains("Conveyor") || tn.Contains("Robot"))
                    sb.AppendLine($"  {tn} on '{mb.gameObject.name}' active={mb.gameObject.activeInHierarchy} pos={mb.transform.position}");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
            File.WriteAllText(OutPath, sb.ToString());
            Debug.Log("[M3 PROBE] Saved -> " + OutPath);
        }
    }
}
