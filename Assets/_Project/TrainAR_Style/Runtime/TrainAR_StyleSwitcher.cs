using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CNC.TrainAR
{
    public enum VisualRenderStyle
    {
        RealisticPBR = 0,
        TrainARStylized = 1
    }

    /// <summary>同一部件在两种展示风格下使用的材质。</summary>
    [Serializable]
    public class MaterialStylePair
    {
        public Material realisticPbr;
        public Material trainArStylized;
    }

    /// <summary>在写实材质与教学描边风格之间切换，保持相机、照明和机器材质一致。</summary>
    public class TrainAR_StyleSwitcher : MonoBehaviour
    {
        public VisualRenderStyle activeStyle = VisualRenderStyle.RealisticPBR;
        [Tooltip("When true (inside SampleScene factory), only swaps this machine's materials without altering global factory lighting/fog/skybox.")]
        public bool preserveSceneEnvironment = false;
        public Camera targetCamera;
        public MeshRenderer floorRenderer;
        public Material floorRealisticPbr;
        public Material floorTrainArStudio;
        public Cubemap factoryReflectionCubemap;
        public Light keyLight;
        public Light fillLight;
        public Volume postProcessVolume;
        public List<MaterialStylePair> materialPairs = new List<MaterialStylePair>();

        public void ApplyStyle(VisualRenderStyle style)
        {
            activeStyle = style;
            bool isPbr = (style == VisualRenderStyle.RealisticPBR);

            // 替换机器渲染材质
            var lookup = new Dictionary<Material, Material>();
            foreach (var pair in materialPairs)
            {
                if (pair == null || pair.realisticPbr == null || pair.trainArStylized == null) continue;
                if (isPbr)
                {
                    lookup[pair.trainArStylized] = pair.realisticPbr;
                    lookup[pair.realisticPbr] = pair.realisticPbr;
                }
                else
                {
                    lookup[pair.realisticPbr] = pair.trainArStylized;
                    lookup[pair.trainArStylized] = pair.trainArStylized;
                }
            }

            foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && lookup.TryGetValue(mats[i], out var target) && target != mats[i])
                    {
                        mats[i] = target;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = mats;
            }

            if (preserveSceneEnvironment)
                return;

            // 切换相机渲染器与背景
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null)
            {
                var urp = targetCamera.GetComponent<UniversalAdditionalCameraData>();
                if (urp != null)
                    urp.SetRenderer(isPbr ? 2 : 1); // 索引 2 为写实展厅，1 为教学描边

                targetCamera.backgroundColor = isPbr
                    ? new Color(0.81f, 0.85f, 0.90f, 1f)   // 写实工业展厅背景
                    : new Color(0.994f, 0.995f, 0.998f, 1f); // 教学风格纯白背景
            }

            // 切换地面材质
            if (floorRenderer != null)
            {
                floorRenderer.sharedMaterial = isPbr ? floorRealisticPbr : floorTrainArStudio;
            }

            // 同步环境反射和照明
            if (isPbr)
            {
                if (factoryReflectionCubemap != null)
                {
                    RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                    RenderSettings.customReflectionTexture = factoryReflectionCubemap;
                    RenderSettings.reflectionIntensity = 0.95f;
                }
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.72f, 0.78f, 0.86f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.56f, 0.62f, 0.70f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.36f, 0.40f, 0.46f, 1f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.81f, 0.85f, 0.90f, 1f);
                RenderSettings.fogStartDistance = 11.5f;
                RenderSettings.fogEndDistance = 30.0f;
                if (postProcessVolume != null) postProcessVolume.enabled = true;
                if (keyLight != null)
                {
                    keyLight.intensity = 1.40f;
                    keyLight.shadowStrength = 0.68f;
                }
                if (fillLight != null) fillLight.intensity = 0.46f;
            }
            else
            {
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
                RenderSettings.fog = false;
                if (postProcessVolume != null) postProcessVolume.enabled = false;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.95f, 0.96f, 0.99f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.88f, 0.90f, 0.94f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.78f, 0.80f, 0.84f, 1f);
                if (keyLight != null)
                {
                    keyLight.intensity = 1.12f;
                    keyLight.shadowStrength = 0.78f;
                }
                if (fillLight != null) fillLight.intensity = 0.36f;
            }
        }
    }
}
