using TMPro;
using UnityEditor;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>用主机的同一套网格和运动节点生成两个从段，设备代码按南、中、北排列。</summary>
    public static class RingBayBuilder
    {
        const float Pitch = 7.60f;
        public static GameObject BuildFollower()
        {
            var master=AssetDatabase.LoadAssetAtPath<GameObject>(ST07_RingSpinningBuilder.PrefabPath);
            if (!master) master=ST07_RingSpinningBuilder.BuildHeroPrefab();
            var root=Object.Instantiate(master);
            root.name="ST07_RingExtensionBay_PBR";
            var machine=root.GetComponent<ST07_RingSpinningAnimator>();
            IndustrialDetails.FinishRing(machine,FactoryUpgradeSharedKit.LoadOrCreateMaterials());
            var follower=root.AddComponent<ST07ExtensionBayAnimator>();
            follower.BindParts(machine);
            Object.DestroyImmediate(machine);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root, ST07_RingSpinningBuilder.ExtBayPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void Number(Transform root,int index)
        {
            var plate=root.Find("00_MainChassis/ServiceCabinet/Serial").GetComponent<TextMeshPro>();
            plate.text=$"07-{index:00}";
            PrefabUtility.RecordPrefabInstancePropertyModifications(plate);
        }

        public static void Place(ST07_RingSpinningAnimator hero, GameObject prefab)
        {
            IndustrialDetails.FinishRing(hero,FactoryUpgradeSharedKit.LoadOrCreateMaterials());
            Number(hero.transform,2);
            foreach (var follower in hero.transform.parent.GetComponentsInChildren<ST07ExtensionBayAnimator>(true))
                Object.DestroyImmediate(follower.gameObject);
            foreach (int direction in new[]{-1,1})
            {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,hero.transform.parent);
                go.name=direction>0?"ST07_ExtBay_North":"ST07_ExtBay_South";
                go.transform.SetPositionAndRotation(hero.transform.TransformPoint(Vector3.right*(direction*Pitch)),hero.transform.rotation);
                go.transform.localScale=hero.transform.localScale;
                var follower=go.GetComponent<ST07ExtensionBayAnimator>();
                follower.source=hero;
                PrefabUtility.RecordPrefabInstancePropertyModifications(follower);
                Number(go.transform,direction+2);
            }
        }

        public static void RefreshThreeBays()
        {
            ST07_RingSpinningBuilder.BuildHeroPrefab();
            var hero=Object.FindObjectOfType<ST07_RingSpinningAnimator>(true);
            if (!hero) throw new System.InvalidOperationException("ST07 main assembly missing");
            // 旧机段上的场景覆盖只适用于已废弃的简化结构。先移走它们，再更新从段预制体。
            foreach (var f in hero.transform.parent.GetComponentsInChildren<ST07ExtensionBayAnimator>(true))
                Object.DestroyImmediate(f.gameObject);
            Place(hero,BuildFollower());
        }
    }
}
