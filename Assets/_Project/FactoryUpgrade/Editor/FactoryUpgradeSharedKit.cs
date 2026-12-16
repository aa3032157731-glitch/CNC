using System.Collections.Generic;
using System.IO;
using CNC.TrainAR.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>设备生成器共用的材质库和装配工具。先建立共享资源，再构造各工位及物流预制体。</summary>
    public static class FactoryUpgradeSharedKit
    {
        public const string PbrMatDir = "Assets/_Project/TrainAR_Style/Materials/PBR_Realistic";
        public const string UpgradeDir = "Assets/_Project/FactoryUpgrade";
        public const string UpgradeMatDir = UpgradeDir + "/Materials";
        public const string UpgradeMeshDir = UpgradeDir + "/Meshes";
        public const string UpgradePrefabDir = UpgradeDir + "/Prefabs";

        /// <summary>生成设备和输送线时共享的材质引用，按机体、金属、纤维和指示灯等用途分配。</summary>
        public struct MaterialSet
        {
            public Material housingWhite;
            public Material panelSilver;
            public Material accentTeal;
            public Material castIron;
            public Material blackOxide;
            public Material machinedSteel;
            public Material machinedBrass;
            public Material flatAluminum;
            public Material cutawayAlloy;
            public Material chamberDark;
            public Material cottonFleece;
            public Material cardClothing;
            public Material rubber;
            public Material impurityMote;
            public Material hmiGlass;
            public Material ledGreen;
            public Material ledAmber;
            public Material ledRed;
            public Material sliverCan;

            // 前中后纺共用材质
            public Material acrylicGlass;
            public Material sparkGlow;
            public Material laserCyan;
            public Material baleWrapWarm;
            public Material safetyYellow;
            public Material rovingCream;
            public Material rubberApron;
            public Material robotOrange;
            public Material yarnBalloonGlow;
        }

        public static MaterialSet LoadOrCreateMaterials()
        {
            Directory.CreateDirectory(UpgradeMatDir);
            Directory.CreateDirectory(UpgradeMeshDir);
            Directory.CreateDirectory(UpgradePrefabDir);

            var m = new MaterialSet
            {
                housingWhite  = LoadPbr("Mat_PBR_HousingWhite.mat"),
                panelSilver   = LoadPbr("Mat_PBR_PanelSilver.mat"),
                accentTeal    = LoadPbr("Mat_PBR_AccentTeal.mat"),
                castIron      = LoadPbr("Mat_PBR_CastIron.mat"),
                blackOxide    = LoadPbr("Mat_PBR_BlackOxide.mat"),
                machinedSteel = LoadPbr("Mat_PBR_MachinedSteel.mat"),
                machinedBrass = LoadPbr("Mat_PBR_MachinedBrass.mat"),
                flatAluminum  = LoadPbr("Mat_PBR_FlatAluminum.mat"),
                cutawayAlloy  = LoadPbr("Mat_PBR_CutawayAlloy.mat"),
                chamberDark   = LoadPbr("Mat_PBR_ChamberDarkSteel.mat"),
                cottonFleece  = LoadPbr("Mat_PBR_CottonFleece.mat"),
                cardClothing  = LoadPbr("Mat_PBR_CardClothing.mat"),
                rubber        = LoadPbr("Mat_PBR_Rubber.mat"),
                impurityMote  = LoadPbr("Mat_PBR_ImpurityMote.mat"),
                hmiGlass      = LoadPbr("Mat_PBR_HmiGlass.mat"),
                ledGreen      = LoadPbr("Mat_PBR_LedGreen.mat"),
                ledAmber      = LoadPbr("Mat_PBR_LedAmber.mat"),
                ledRed        = LoadPbr("Mat_PBR_LedRed.mat"),
                sliverCan     = LoadPbr("Mat_PBR_SliverCan.mat"),

                acrylicGlass    = GetOrCreateAcrylicGlass(),
                sparkGlow       = GetOrCreateEmissiveMat("Mat_PBR_SparkGlow.mat", new Color(1.0f, 0.56f, 0.12f, 1f), new Color(4.0f, 1.8f, 0.25f, 1f)),
                laserCyan       = GetOrCreateEmissiveMat("Mat_PBR_LaserCyan.mat", new Color(0.18f, 0.85f, 1.0f, 1f), new Color(0.35f, 2.2f, 2.8f, 1f)),
                baleWrapWarm    = GetOrCreateBaleWrapMat(),
                safetyYellow    = GetOrCreateOpaqueLitMat("Mat_PBR_SafetyYellow.mat", new Color(0.92f, 0.72f, 0.14f, 1f), 0.12f, 0.55f),
                rovingCream     = GetOrCreateOpaqueLitMat("Mat_PBR_RovingCream.mat", new Color(0.97f, 0.94f, 0.84f, 1f), 0.02f, 0.24f),
                rubberApron     = GetOrCreateOpaqueLitMat("Mat_PBR_RubberApron.mat", new Color(0.22f, 0.27f, 0.34f, 1f), 0.06f, 0.38f),
                robotOrange     = GetOrCreateOpaqueLitMat("Mat_PBR_RobotOrange.mat", new Color(0.94f, 0.44f, 0.10f, 1f), 0.18f, 0.62f),
                yarnBalloonGlow = GetOrCreateYarnBalloonMat()
            };
            return m;
        }

        private static Material LoadPbr(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{PbrMatDir}/{fileName}");
        }

        private static Material GetOrCreateAcrylicGlass()
        {
            string path = $"{UpgradeMatDir}/Mat_PBR_AcrylicGlass.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            mat.SetFloat("_Surface", 1f); // 透明表面
            mat.SetFloat("_Blend", 0f);   // 透明度混合
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", new Color(0.76f, 0.90f, 0.98f, 0.26f));
            mat.SetFloat("_Metallic", 0.05f);
            mat.SetFloat("_Smoothness", 0.94f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateYarnBalloonMat()
        {
            string path = $"{UpgradeMatDir}/Mat_PBR_YarnBalloonGlow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", new Color(0.88f, 0.96f, 1.0f, 0.32f));
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.24f, 0.62f, 0.85f, 1f));
            mat.SetFloat("_Smoothness", 0.85f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateEmissiveMat(string fileName, Color baseCol, Color emissiveCol)
        {
            string path = $"{UpgradeMatDir}/{fileName}";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            mat.SetColor("_BaseColor", baseCol);
            mat.SetFloat("_Metallic", 0.1f);
            mat.SetFloat("_Smoothness", 0.8f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissiveCol);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateOpaqueLitMat(string fileName, Color baseCol, float metallic, float smoothness)
        {
            string path = $"{UpgradeMatDir}/{fileName}";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            mat.SetColor("_BaseColor", baseCol);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateBaleWrapMat()
        {
            string path = $"{UpgradeMatDir}/Mat_PBR_BaleWrapWarm.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var cottonSrc = LoadPbr("Mat_PBR_CottonFleece.mat");
            if (mat == null)
            {
                mat = cottonSrc != null ? new Material(cottonSrc) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (cottonSrc != null) mat.CopyPropertiesFromMaterial(cottonSrc);
            mat.SetColor("_BaseColor", new Color(0.95f, 0.92f, 0.85f, 1f));
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // 资源与层级工具

        public static Mesh SaveMeshAsset(string subfolder, string assetName, Mesh mesh)
        {
            string dir = $"{UpgradeMeshDir}/{subfolder}";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.indexFormat = mesh.indexFormat;
                existing.vertices = mesh.vertices;
                existing.normals = mesh.normals;
                existing.uv = mesh.uv;
                existing.colors = mesh.colors;
                existing.tangents = mesh.tangents;
                existing.subMeshCount = mesh.subMeshCount;
                for (int s = 0; s < mesh.subMeshCount; s++)
                    existing.SetTriangles(mesh.GetTriangles(s), s);
                existing.RecalculateBounds();
                existing.UploadMeshData(false);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static GameObject CreateSubRoot(Transform parent, string name, Vector3 localPos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        public static GameObject AttachMesh(GameObject host, string subfolder, string assetName, Mesh mesh,
            Material[] materials, bool addCollider = true, bool castShadows = true)
        {
            Mesh saved = SaveMeshAsset(subfolder, assetName, mesh);
            var go = new GameObject(assetName);
            go.transform.SetParent(host.transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = saved;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = castShadows;
            if (addCollider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = saved.bounds.center;
                bc.size = Vector3.Max(saved.bounds.size, new Vector3(0.05f, 0.05f, 0.05f));
            }
            return go;
        }

        public static Transform[] SpawnDynamicInstances(Transform parent, string prefix, int count, Mesh sharedMesh, Material mat)
        {
            var arr = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"{prefix}_{i:D2}");
                go.transform.SetParent(parent, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                arr[i] = go.transform;
            }
            return arr;
        }

        // 通用工业装配体

        /// <summary>生成三色信号灯并返回可独立控制的发光部件。</summary>
        public static void AttachBeaconTower(Transform parent, string subfolder, string prefix, Vector3 baseLocalPos,
            MaterialSet mats, out Renderer greenR, out Renderer amberR, out Renderer redR, out Light haloLight)
        {
            var poleGo = CreateSubRoot(parent, $"{prefix}_BeaconTower", baseLocalPos);

            var poleMk = new TrainAR_MeshKit();
            poleMk.AddBeveledCylinder(new Vector3(0f, 0.025f, 0f), 0.058f, 0.05f, 18, 0.008f, null, 0);
            poleMk.AddBeveledCylinder(new Vector3(0f, 0.16f, 0f), 0.018f, 0.24f, 14, 0.003f, null, 1);
            poleMk.AddBeveledCylinder(new Vector3(0f, 0.455f, 0f), 0.048f, 0.026f, 18, 0.006f, null, 0);
            AttachMesh(poleGo, subfolder, $"{prefix}_BeaconPole_Mesh", poleMk.BuildMesh("BeaconPole", 35f),
                new[] { mats.blackOxide, mats.machinedSteel }, false);

            Mesh lensMesh = BuildLensRingMesh();
            greenR = CreateBeaconLens(poleGo.transform, "Beacon_Green", 0.305f, lensMesh, mats.ledGreen);
            amberR = CreateBeaconLens(poleGo.transform, "Beacon_Amber", 0.365f, lensMesh, mats.ledAmber);
            redR   = CreateBeaconLens(poleGo.transform, "Beacon_Red",   0.425f, lensMesh, mats.ledRed);

            var lightGo = new GameObject("BeaconHaloLight");
            lightGo.transform.SetParent(poleGo.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.38f, 0f);
            haloLight = lightGo.AddComponent<Light>();
            haloLight.type = LightType.Point;
            haloLight.range = 2.4f;
            haloLight.intensity = 1.0f;
            haloLight.color = new Color(0.20f, 0.92f, 0.54f);
            haloLight.shadows = LightShadows.None;
        }

        private static Mesh _sharedLensMesh;
        private static Mesh BuildLensRingMesh()
        {
            if (_sharedLensMesh != null) return _sharedLensMesh;
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledCylinder(Vector3.zero, 0.044f, 0.054f, 20, 0.005f, null, 0);
            _sharedLensMesh = SaveMeshAsset("Shared", "Shared_BeaconLens_Mesh", mk.BuildMesh("BeaconLens", 40f));
            return _sharedLensMesh;
        }

        private static Renderer CreateBeaconLens(Transform parent, string name, float y, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return mr;
        }

        /// <summary>生成带倾角的触控操作台。</summary>
        public static Mesh BuildHmiConsoleMesh(Vector3 basePos, float yawDeg)
        {
            var mk = new TrainAR_MeshKit();
            Quaternion rY = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 P(Vector3 lp) => basePos + rY * lp;

            // 立柱和底板
            mk.AddBeveledBox(P(new Vector3(0f, 0.03f, 0f)), new Vector3(0.24f, 0.06f, 0.24f), 0.01f, rY, 0);
            mk.AddBeveledCylinder(P(new Vector3(0f, 0.56f, 0f)), 0.036f, 1.04f, 16, 0.006f, rY, 1);

            // 倾斜边框
            Quaternion tilt = rY * Quaternion.Euler(-22f, 0f, 0f);
            Vector3 headC = P(new Vector3(0f, 1.14f, -0.04f));
            mk.AddBeveledBox(headC, new Vector3(0.46f, 0.34f, 0.07f), 0.016f, tilt, 0);

            // 内嵌发光屏幕
            Vector3 scrPos = headC + tilt * new Vector3(0f, 0.035f, -0.038f);
            float hw = 0.195f, hh = 0.112f;
            Vector3 sBL = scrPos + tilt * new Vector3(-hw, -hh, 0f);
            Vector3 sTL = scrPos + tilt * new Vector3(-hw, +hh, 0f);
            Vector3 sTR = scrPos + tilt * new Vector3(+hw, +hh, 0f);
            Vector3 sBR = scrPos + tilt * new Vector3(+hw, -hh, 0f);
            mk.AddQuadUV(sBL, sTL, sTR, sBR,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
                2, 1f, true);

            // 绿色启动按钮与红色急停按钮
            Vector3 stopPos = headC + tilt * new Vector3(0.13f, -0.115f, -0.048f);
            mk.AddBeveledCylinder(stopPos, 0.026f, 0.026f, 16, 0.006f, tilt * Quaternion.Euler(90f, 0f, 0f), 3);
            Vector3 goPos = headC + tilt * new Vector3(0.05f, -0.115f, -0.042f);
            mk.AddBeveledCylinder(goPos, 0.018f, 0.018f, 14, 0.004f, tilt * Quaternion.Euler(90f, 0f, 0f), 4);

            return mk.BuildMesh("HmiConsole_Mesh", 38f);
        }

        /// <summary>构造带错列针齿的打手滚筒。</summary>
        public static Mesh BuildSpikedBeaterMesh(float radius, float lengthZ, int toothRows, int teethPerRow, float toothHeight)
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);

            // 钢制滚筒和阶梯轴
            mk.AddBeveledCylinder(Vector3.zero, radius, lengthZ, 28, 0.012f, axisZ, 0);
            mk.AddBeveledCylinder(Vector3.zero, radius * 0.24f, lengthZ + 0.26f, 16, 0.008f, axisZ, 1);

            // 端部法兰加强环
            mk.AddBeveledCylinder(new Vector3(0f, 0f, -lengthZ * 0.46f), radius + 0.016f, 0.028f, 24, 0.005f, axisZ, 1);
            mk.AddBeveledCylinder(new Vector3(0f, 0f,  lengthZ * 0.46f), radius + 0.016f, 0.028f, 24, 0.005f, axisZ, 1);

            // 沿螺旋错开针齿
            for (int r = 0; r < toothRows; r++)
            {
                float z = Mathf.Lerp(-lengthZ * 0.40f, lengthZ * 0.40f, r / (float)Mathf.Max(1, toothRows - 1));
                float angleOffset = (r % 2) * (180f / teethPerRow);
                for (int t = 0; t < teethPerRow; t++)
                {
                    float angDeg = angleOffset + (t * 360f / teethPerRow);
                    float ang = angDeg * Mathf.Deg2Rad;
                    Vector3 pos = new Vector3(Mathf.Cos(ang) * (radius + toothHeight * 0.45f), Mathf.Sin(ang) * (radius + toothHeight * 0.45f), z);
                    Quaternion rot = Quaternion.Euler(0f, 0f, angDeg - 90f);
                    mk.AddBeveledBox(pos, new Vector3(0.018f, toothHeight, 0.022f), 0.003f, rot, 2);
                }
            }
            return mk.BuildMesh("SpikedBeater_Mesh", 36f);
        }

        /// <summary>生成蓬松棉束网格。</summary>
        public static Mesh BuildFluffyCottonTuftMesh(string subfolder, string name, float radius)
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(Vector3.zero, new Vector3(radius * 2.1f, radius * 1.35f, radius * 1.45f), radius * 0.42f, null, 0, 0.90f, 1.0f);
            mk.AddBeveledBox(new Vector3(radius * 0.55f, radius * 0.20f, radius * 0.25f), new Vector3(radius * 1.25f, radius * 1.05f, radius * 1.05f), radius * 0.35f, Quaternion.Euler(14f, 22f, -12f), 0, 0.92f, 1.0f);
            mk.AddBeveledBox(new Vector3(-radius * 0.52f, -radius * 0.14f, -radius * 0.20f), new Vector3(radius * 1.15f, radius * 0.98f, radius * 1.02f), radius * 0.34f, Quaternion.Euler(-12f, -18f, 15f), 0, 0.90f, 1.0f);
            return SaveMeshAsset(subfolder, name, mk.BuildMesh(name, 55f));
        }

        /// <summary>生成用于报警演示的尖角火花。</summary>
        public static Mesh BuildSparkBurstMesh(string subfolder, string name, float radius)
        {
            var mk = new TrainAR_MeshKit();
            for (int i = 0; i < 6; i++)
            {
                Quaternion rot = Quaternion.Euler(i * 37f, i * 63f, i * 29f);
                mk.AddBeveledBox(Vector3.zero, new Vector3(radius * 2.4f, radius * 0.36f, radius * 0.36f), radius * 0.08f, rot, 0);
            }
            return SaveMeshAsset(subfolder, name, mk.BuildMesh(name, 30f));
        }

        /// <summary>构造带脚轮的圆柱条筒。</summary>
        public static Mesh BuildSliverCanMesh(string subfolder, string name, float radius, float height, bool cutawayFront, bool filledWithSliver, bool dynamicStackBase = false)
        {
            var mk = new TrainAR_MeshKit();
            // 底裙及四个落地脚轮
            mk.AddBeveledCylinder(new Vector3(0f, 0.03f, 0f), radius * 0.96f, 0.06f, 24, 0.008f, null, 3);
            mk.AddBeveledCylinder(new Vector3(0f, 0.08f, 0f), radius + 0.014f, 0.045f, 24, 0.006f, null, 1);

            if (!cutawayFront)
            {
                mk.AddBeveledCylinder(new Vector3(0f, height * 0.5f + 0.04f, 0f), radius, height - 0.08f, 24, 0.010f, null, 0, 0.82f, 1.0f);
                mk.AddBeveledCylinder(new Vector3(0f, height, 0f), radius + 0.018f, 0.04f, 24, 0.008f, null, 1);
                if (filledWithSliver)
                {
                    // 筒口的螺旋棉条
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * 72f * Mathf.Deg2Rad;
                        mk.AddBeveledCylinder(new Vector3(Mathf.Cos(a) * radius * 0.42f, height + 0.015f, Mathf.Sin(a) * radius * 0.42f),
                            radius * 0.36f, 0.065f, 14, 0.025f, null, 2);
                    }
                    mk.AddBeveledCylinder(new Vector3(0f, height + 0.02f, 0f), radius * 0.48f, 0.07f, 16, 0.025f, null, 2);
                }
            }
            else
            {
                // 保留背面 210 度筒壁以显示内部
                int segs = 18;
                float innerR = radius - 0.020f;
                float y0 = 0.09f, y1 = height - 0.02f;
                for (int i = 0; i < segs; i++)
                {
                    float a0 = Mathf.Lerp(-18f, 198f, i / (float)segs) * Mathf.Deg2Rad;
                    float a1 = Mathf.Lerp(-18f, 198f, (i + 1) / (float)segs) * Mathf.Deg2Rad;
                    float ca0 = Mathf.Cos(a0), sa0 = Mathf.Sin(a0);
                    float ca1 = Mathf.Cos(a1), sa1 = Mathf.Sin(a1);
                    Vector3 o00 = new Vector3(ca0 * radius, y0, sa0 * radius);
                    Vector3 o10 = new Vector3(ca1 * radius, y0, sa1 * radius);
                    Vector3 o11 = new Vector3(ca1 * radius, y1, sa1 * radius);
                    Vector3 o01 = new Vector3(ca0 * radius, y1, sa0 * radius);
                    mk.AddQuad(o00, o01, o11, o10, 0, 0.80f, 1.0f, 1.0f, 0.80f);

                    Vector3 i00 = new Vector3(ca0 * innerR, y0, sa0 * innerR);
                    Vector3 i10 = new Vector3(ca1 * innerR, y0, sa1 * innerR);
                    Vector3 i11 = new Vector3(ca1 * innerR, y1, sa1 * innerR);
                    Vector3 i01 = new Vector3(ca0 * innerR, y1, sa0 * innerR);
                    mk.AddQuad(i10, i11, i01, i00, 1, 0.72f, 0.88f, 0.88f, 0.72f);
                    mk.AddQuad(o01, i01, i11, o11, 1, 1f, 1f, 1f, 1f);

                    // 封闭两侧剖切边缘
                    if (i == 0) mk.AddQuad(i00, i01, o01, o00, 1, 0.9f, 0.9f, 0.9f, 0.9f);
                    if (i == segs - 1) mk.AddQuad(o10, o11, i11, i10, 1, 0.9f, 0.9f, 0.9f, 0.9f);
                }
                // 内底板
                mk.AddBeveledCylinder(new Vector3(0f, 0.095f, 0f), innerR * 0.96f, 0.025f, 20, 0.004f, null, 1);

                if (!dynamicStackBase)
                {
                    // 静态展示用弹簧与托板
                    float plateY = filledWithSliver ? height * 0.36f : height * 0.78f;
                    int springRings = 5;
                    for (int r = 0; r < springRings; r++)
                    {
                        float sy = Mathf.Lerp(0.13f, plateY - 0.03f, r / (float)(springRings - 1));
                        mk.AddBeveledCylinder(new Vector3(0f, sy, 0f), radius * 0.56f, 0.020f, 18, 0.005f, null, 1);
                    }
                    mk.AddBeveledCylinder(new Vector3(0f, plateY, 0f), innerR * 0.86f, 0.028f, 20, 0.005f, null, 1);

                    if (filledWithSliver)
                    {
                        // 限制螺旋半径，使棉条位于筒内
                        int layers = 6;
                        for (int l = 0; l < layers; l++)
                        {
                            float ly = Mathf.Lerp(plateY + 0.06f, height - 0.05f, l / (float)(layers - 1));
                            float offA = l * 1.15f;
                            mk.AddBeveledCylinder(new Vector3(Mathf.Cos(offA) * radius * 0.10f, ly, Mathf.Sin(offA) * radius * 0.10f),
                                radius * 0.68f, 0.082f, 18, 0.032f, null, 2);
                        }
                    }
                }
            }

            return SaveMeshAsset(subfolder, name, mk.BuildMesh(name, 42f));
        }

        /// <summary>生成带动态托板、弹簧和棉条的剖视条筒。</summary>
        public static DynamicCutawayCanRig SpawnDynamicCutawaySliverCan(
            Transform parent, string canName, Vector3 localPos, string meshSub, string meshPrefix,
            float radius, float height, MaterialSet mats, Material coilMat, float initialFill, bool addCollider = false)
        {
            Mesh shellMesh = BuildSliverCanMesh(meshSub, $"{meshPrefix}_CutShell_Mesh", radius, height, true, false, true);

            // 弹簧原始高度为 0.50，运行时按目标高度换算缩放
            var spMk = new TrainAR_MeshKit();
            for (int r = 0; r < 6; r++)
            {
                float sy = Mathf.Lerp(0.03f, 0.47f, r / 5f);
                spMk.AddBeveledCylinder(new Vector3(0f, sy, 0f), radius * 0.54f, 0.026f, 18, 0.006f, null, 0);
            }
            Mesh springMesh = SaveMeshAsset(meshSub, $"{meshPrefix}_Spring_Mesh", spMk.BuildMesh($"{meshPrefix}_Spring", 40f));

            // 托板半径小于筒壁内径
            var plMk = new TrainAR_MeshKit();
            plMk.AddBeveledCylinder(Vector3.zero, (radius - 0.024f) * 0.88f, 0.026f, 20, 0.005f, null, 0);
            Mesh plateMesh = SaveMeshAsset(meshSub, $"{meshPrefix}_Plate_Mesh", plMk.BuildMesh($"{meshPrefix}_Plate", 40f));

            // 棉条堆的标准高度为 1
            var stMk = new TrainAR_MeshKit();
            const int layers = 6;
            for (int l = 0; l < layers; l++)
            {
                float ly = (l + 0.5f) / layers;
                float a = l * 1.15f;
                stMk.AddBeveledCylinder(
                    new Vector3(Mathf.Cos(a) * radius * 0.095f, ly, Mathf.Sin(a) * radius * 0.095f),
                    radius * 0.66f, 0.155f, 18, 0.045f, null, 0);
            }
            Mesh stackMesh = SaveMeshAsset(meshSub, $"{meshPrefix}_CoilStack_Mesh", stMk.BuildMesh($"{meshPrefix}_CoilStack", 50f));

            var canGo = CreateSubRoot(parent, canName, localPos);
            canGo.AddComponent<MeshFilter>().sharedMesh = shellMesh;
            canGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.sliverCan, mats.machinedSteel, coilMat, mats.blackOxide };
            if (addCollider)
            {
                var bc = canGo.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, height * 0.5f, 0f);
                bc.size = new Vector3(radius * 2.1f, height, radius * 2.1f);
            }

            var spGo = CreateSubRoot(canGo.transform, "DynamicSpring");
            spGo.AddComponent<MeshFilter>().sharedMesh = springMesh;
            spGo.AddComponent<MeshRenderer>().sharedMaterial = mats.machinedSteel;

            var plGo = CreateSubRoot(canGo.transform, "FollowerPlate");
            plGo.AddComponent<MeshFilter>().sharedMesh = plateMesh;
            plGo.AddComponent<MeshRenderer>().sharedMaterial = mats.machinedSteel;

            var stGo = CreateSubRoot(canGo.transform, "DynamicCoilStack");
            stGo.AddComponent<MeshFilter>().sharedMesh = stackMesh;
            stGo.AddComponent<MeshRenderer>().sharedMaterial = coilMat;

            var rig = new DynamicCutawayCanRig
            {
                root = canGo.transform,
                springTransform = spGo.transform,
                followerPlate = plGo.transform,
                coilStack = stGo.transform,
                canHeight = height
            };
            rig.ApplyFill(initialFill);
            return rig;
        }

        /// <summary>构建两端渐缩的粗纱管。</summary>
        public static Mesh BuildRovingBobbinMesh(string subfolder, string name, float coreR, float yarnR, float height)
        {
            var mk = new TrainAR_MeshKit();
            // 内管及两端传动盘
            mk.AddBeveledCylinder(new Vector3(0f, height * 0.5f, 0f), coreR, height, 18, 0.004f, null, 0);
            mk.AddBeveledCylinder(new Vector3(0f, 0.022f, 0f), yarnR * 0.86f, 0.028f, 18, 0.005f, null, 0);
            mk.AddBeveledCylinder(new Vector3(0f, height - 0.015f, 0f), coreR * 1.35f, 0.032f, 16, 0.005f, null, 2);

            // 分段形成双锥卷绕层
            float midY = height * 0.50f;
            float bodyH = height * 0.60f;
            mk.AddBeveledCylinder(new Vector3(0f, midY, 0f), yarnR, bodyH, 22, yarnR * 0.24f, null, 1, 0.88f, 1.0f);
            mk.AddBeveledCylinder(new Vector3(0f, midY + bodyH * 0.44f, 0f), yarnR * 0.76f, height * 0.14f, 20, yarnR * 0.20f, null, 1, 0.92f, 1.0f);
            mk.AddBeveledCylinder(new Vector3(0f, midY - bodyH * 0.44f, 0f), yarnR * 0.76f, height * 0.14f, 20, yarnR * 0.20f, null, 1, 0.85f, 0.95f);

            return SaveMeshAsset(subfolder, name, mk.BuildMesh(name, 48f));
        }

        /// <summary>构建细长锥形管纱。</summary>
        public static Mesh BuildSpinningCopMesh(string subfolder, string name, float tubeR, float yarnR, float height)
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledCylinder(new Vector3(0f, height * 0.5f, 0f), tubeR, height, 14, 0.002f, null, 0);
            mk.AddBeveledCylinder(new Vector3(0f, 0.014f, 0f), tubeR * 1.42f, 0.024f, 14, 0.003f, null, 0);
            // 锥形纱层
            mk.AddBeveledCylinder(new Vector3(0f, height * 0.34f, 0f), yarnR, height * 0.46f, 16, yarnR * 0.22f, null, 1);
            mk.AddBeveledCylinder(new Vector3(0f, height * 0.64f, 0f), yarnR * 0.72f, height * 0.16f, 16, yarnR * 0.18f, null, 1);
            return SaveMeshAsset(subfolder, name, mk.BuildMesh(name, 46f));
        }

        /// <summary>生成交叉卷绕的成品筒纱。</summary>
        public static Mesh BuildYarnConeMesh(string subfolder, string name, float baseR, float topR, float height)
        {
            var mk = new TrainAR_MeshKit();
            // 两端露出的锥形纸芯
            Vector2[] coreProfile =
            {
                new Vector2(0f, 0f),
                new Vector2(baseR * 0.42f, 0f),
                new Vector2(baseR * 0.42f, height * 0.05f),
                new Vector2(topR * 0.50f, height * 0.94f),
                new Vector2(topR * 0.46f, height * 1.07f),
                new Vector2(topR * 0.34f, height * 1.07f),
                new Vector2(topR * 0.32f, height * 0.96f),
                new Vector2(0f, height * 0.96f)
            };
            mk.AddLathe(coreProfile, 22, Vector3.zero, Quaternion.identity, 0, 0.85f, 1.0f);

            // 平滑的锥形卷装
            float yBot = height * 0.04f;
            float yTop = height * 0.93f;
            float shoulder = height * 0.09f;
            Vector2[] yarnProfile =
            {
                new Vector2(baseR * 0.40f, yBot),
                new Vector2(baseR * 0.88f, yBot),
                new Vector2(baseR * 0.98f, yBot + shoulder * 0.45f),
                new Vector2(baseR * 1.00f, yBot + shoulder),
                new Vector2(Mathf.Lerp(baseR, topR, 0.35f) * 1.015f, Mathf.Lerp(yBot + shoulder, yTop - shoulder, 0.35f)),
                new Vector2(Mathf.Lerp(baseR, topR, 0.70f) * 1.008f, Mathf.Lerp(yBot + shoulder, yTop - shoulder, 0.70f)),
                new Vector2(topR * 0.98f, yTop - shoulder),
                new Vector2(topR * 0.90f, yTop - shoulder * 0.35f),
                new Vector2(topR * 0.50f, yTop),
                new Vector2(topR * 0.46f, yTop)
            };
            mk.AddLathe(yarnProfile, 24, Vector3.zero, Quaternion.identity, 1, 0.88f, 1.0f, 2f, 1.5f);

            return SaveMeshAsset(subfolder, name, mk.BuildMesh(name, 54f));
        }
    }
}
