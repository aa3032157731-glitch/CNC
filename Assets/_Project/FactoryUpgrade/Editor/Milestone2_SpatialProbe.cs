using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>输出中纺旧设备与交互节点的位置，作为迁移定位依据。</summary>
    public static class Milestone2_SpatialProbe
    {
        private const string OutPath = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\scratch\m2_midspinning_probe.txt";

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            var sb = new StringBuilder();
            sb.AppendLine("=== MILESTONE 2 MID-SPINNING SPATIAL PROBE ===");

            var st03Hero = GameObject.Find("ST03_CardingMachine_Hero");
            if (st03Hero != null)
                sb.AppendLine($"ST03_Hero coiler world pos: {st03Hero.transform.TransformPoint(new Vector3(1.85f, 0f, 0f))}");
            var st03U2 = GameObject.Find("ST03_CardingMachine_Unit2");
            if (st03U2 != null)
                sb.AppendLine($"ST03_Unit2 coiler world pos: {st03U2.transform.TransformPoint(new Vector3(1.85f, 0f, 0f))}");

            var scene = EditorSceneManager.GetActiveScene();
            sb.AppendLine("\n--- ALL ACTIVE ROOT OBJECTS IN MID-SPINNING ZONE (X:-50..160, Z:-5..270) ---");
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.activeInHierarchy) continue;
                var mrs = root.GetComponentsInChildren<Renderer>(false);
                if (mrs.Length == 0)
                {
                    if (root.name.Contains("ST-04") || root.name.Contains("ST-05") || root.name.Contains("ST-06") || root.name.Contains("ST-07") || root.name.Contains("Marker") || root.name.Contains("Interact") || root.name.Contains("Beacon"))
                        sb.AppendLine($"  [NO-MR] '{root.name}' pos={root.transform.position} rot={root.transform.eulerAngles}");
                    continue;
                }
                Bounds b = mrs[0].bounds;
                for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);

                if (b.max.x >= -50f && b.min.x <= 165f && b.max.z >= -5f && b.min.z <= 270f)
                {
                    sb.AppendLine($"  OBJ '{root.name}' pos={root.transform.position} rot={root.transform.eulerAngles} scale={root.transform.localScale} mrs={mrs.Length}");
                    sb.AppendLine($"      center={b.center} size={b.size} min={b.min} max={b.max}");
                    if (root.name.Contains("末并") || root.name.Contains("卷筒") || root.name.Contains("梳卷") || root.name.Contains("产线") || root.name.Contains("洗砂") || root.name.Contains("棉线"))
                    {
                        for (int c = 0; c < Mathf.Min(root.transform.childCount, 20); c++)
                        {
                            var ch = root.transform.GetChild(c);
                            var cmrs = ch.GetComponentsInChildren<Renderer>(false);
                            if (cmrs.Length == 0) continue;
                            Bounds cb = cmrs[0].bounds;
                            for (int j = 1; j < cmrs.Length; j++) cb.Encapsulate(cmrs[j].bounds);
                            sb.AppendLine($"      CHILD '{ch.name}' active={ch.gameObject.activeSelf} center={cb.center} size={cb.size} min={cb.min} max={cb.max}");
                        }
                    }
                }
            }

            // 同时列出拾取、铭牌与状态灯子节点
            sb.AppendLine("\n--- BEACON / INTERACT / MARKER OBJECTS FOR ST-04..ST-07 ---");
            foreach (var tr in Object.FindObjectsOfType<Transform>(true))
            {
                string n = tr.name;
                if ((n.StartsWith("Beacon_ST-0") || n.StartsWith("Interact_ST-0") || n.StartsWith("Marker_ST-0")) &&
                    (n.Contains("04") || n.Contains("05") || n.Contains("06") || n.Contains("07")))
                {
                    var bc = tr.GetComponent<BoxCollider>();
                    string colInfo = bc != null ? $" boxSize={bc.size}" : "";
                    sb.AppendLine($"  '{n}' active={tr.gameObject.activeInHierarchy} pos={tr.position}{colInfo}");
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
            File.WriteAllText(OutPath, sb.ToString());
            Debug.Log("[M2 PROBE] Saved -> " + OutPath);
        }
    }
}
