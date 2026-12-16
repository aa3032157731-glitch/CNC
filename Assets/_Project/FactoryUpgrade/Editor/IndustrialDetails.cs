using CNC.DigitalTwin;
using CNC.TrainAR.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using Kit = CNC.FactoryUpgrade.Editor.FactoryUpgradeSharedKit;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>将细节附着在对应装配体上，使其随零件一起移动。</summary>
    public static class IndustrialDetails
    {
        const string Sub = "IndustrialDetails";
        static readonly Quaternion Face = Quaternion.Euler(90,0,0);
        static readonly Quaternion Axle = Quaternion.Euler(0,0,90);

        public static void Nameplate(Transform parent,string name,string code,Vector3 p,float height)
        {
            var go = new GameObject(name,typeof(RectTransform));
            go.transform.SetParent(parent,false);
            var text = go.AddComponent<TextMeshPro>();
            text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/Fonts/CNC_Sans_Bold_SDF.asset");
            text.fontSize=height*10;
            text.alignment=TextAlignmentOptions.Center;
            text.enableWordWrapping=false;
            text.rectTransform.sizeDelta=new Vector2(height*12,height*1.35f);
            text.transform.localPosition=p;
            text.text=code;
        }

        static GameObject Group(Transform parent,string name)
        {
            var old=parent.Find(name);
            if(old) return old.gameObject;
            return Kit.CreateSubRoot(parent,name);
        }

        static void Block(Transform parent,string name,Vector3 p,Vector3 size,Quaternion rotation)
        {
            var go=Kit.CreateSubRoot(parent,name,p);
            go.transform.localRotation=rotation;
            go.AddComponent<BoxCollider>().size=size;
        }

        public static void Apply()
        {
            var floor=GameObject.Find("__SafetyColliders/SafetyFloor_Workshop2");
            floor.transform.position=TransferPassage.SafetyCenter;
            floor.GetComponent<BoxCollider>().size=TransferPassage.SafetySize;
            var bridge=GameObject.Find("TransferRamp_WalkCollider").transform.parent;
            var m=Kit.LoadOrCreateMaterials();
            var hero=Object.FindObjectOfType<ST07_RingSpinningAnimator>();
            var warehouse=Object.FindObjectOfType<ST09_VisionWarehouseAnimator>();
            if(Object.FindObjectsOfType<ST07ExtensionBayAnimator>().Length!=2)
                RingBayBuilder.RefreshThreeBays();
            FinishRing(hero,m);
            // 限制近景补光的作用范围
            TuneLight("ST07_HeroCavityFill", 4.9f, 25f);
            TuneLight("ST07_HeroKeyLight", 6.1f, 51f);
            TuneLight("SortingPortal_EntryKey", 4.4f, 36f);
            TuneLight("TransferBridge_MidLight", 4.15f, 25f);
            TuneLight("ST09_VisionTunnelKey", 6.3f, 45f);
            Portal(bridge,m);
            TransferPortalCollision.OpenBay();
            TransferPortalCollision.Verify();
            Inspection(warehouse.transform,m);
            Racks(warehouse.transform.Find("05_SmartRackMatrix"),m);
            ST09_VisionWarehouseBuilder.BuildExportCartonPalletMesh();
        }

        static void TuneLight(string name,float intensity,float range)
        {
            var light=GameObject.Find(name)?.GetComponent<Light>();
            if (!light) return;
            light.intensity=intensity;
            light.range=range;
            EditorUtility.SetDirty(light);
        }

        internal static void FinishRing(ST07_RingSpinningAnimator hero,Kit.MaterialSet m)
        {
            var chassis=hero.transform.Find("00_MainChassis");
            Cabinet(chassis,m);
            RearWinding(hero,m);
            if(chassis.Find("DriveCover"))return;
            var frame=Group(chassis,"DriveCover");
            var cover=new TrainAR_MeshKit();
            cover.AddBeveledBox(new Vector3(-3.286f,1.085f,-.335f),new Vector3(.99f,1.58f,.023f),.006f,null,0);
            string guardPath=Kit.UpgradeMatDir+"/Mat_DriveInspectionGlass.mat";
            var guard=AssetDatabase.LoadAssetAtPath<Material>(guardPath);
            if(!guard)
            {
                guard=new Material(m.acrylicGlass);
                AssetDatabase.CreateAsset(guard,guardPath);
            }
            guard.SetColor("_BaseColor",new Color(.62f,.81f,.92f,.055f));
            guard.SetFloat("_Smoothness",.69f);
            EditorUtility.SetDirty(guard);
            Kit.AttachMesh(frame,Sub,"GearWindow",cover.BuildMesh("GearWindow"),new[]{guard},false,false);
            var metal=new TrainAR_MeshKit();
            foreach(float y in new[]{.309f,1.862f})
                metal.AddBeveledBox(new Vector3(-3.298f,y,-.352f),new Vector3(1.07f,.038f,.071f),.004f,null,0);
            foreach(float x in new[]{-3.79f,-2.811f})
            {
                metal.AddBeveledBox(new Vector3(x,1.085f,-.352f),new Vector3(.042f,1.54f,.071f),.004f,null,0);
                foreach(float y in new[]{.36f,1.09f,1.81f})
                    metal.AddBeveledCylinder(new Vector3(x,y,-.392f),.014f,.015f,6,.002f,Face,1);
            }
            for(int i=0;i<8;i++)
            {
                float x=-2.26f+i*.75f;
                metal.AddBeveledBox(new Vector3(x,.342f,-.49f),new Vector3(.736f,.207f,.074f),.009f,null,2);
                for(int j=0;j<3;j++) metal.AddSimpleBox(new Vector3(x-.135f,.29f+.032f*j,-.531f),
                    new Vector3(.256f,.012f,.009f),Quaternion.identity,0);
                metal.AddBeveledBox(new Vector3(x+.247f,.355f,-.539f),new Vector3(.119f,.027f,.017f),.004f,null,1);
            }
            Kit.AttachMesh(frame,Sub,"RingInspection",metal.BuildMesh("RingInspection"),new[]{m.blackOxide,m.machinedSteel,m.panelSilver},false);
        }

        static void RearWinding(ST07_RingSpinningAnimator hero,Kit.MaterialSet m)
        {
            var chassis=hero.transform.Find("00_MainChassis");
            if(chassis.Find("RearWinding")) return;
            var group=Group(chassis,"RearWinding");
            var body=new TrainAR_MeshKit();
            var rail=new TrainAR_MeshKit();
            var drive=new TrainAR_MeshKit();
            var path=new TrainAR_MeshKit();
            body.AddBeveledBox(new Vector3(.36f,1.13f,.389f),new Vector3(5.98f,1.47f,.016f),.004f,null,0);
            body.AddBeveledBox(new Vector3(.36f,.72f,.511f),new Vector3(5.98f,.093f,.235f),.009f,null,2);
            body.AddBeveledBox(new Vector3(.36f,1.86f,.51f),new Vector3(5.98f,.09f,.231f),.009f,null,2);
            drive.AddBeveledCylinder(Vector3.zero,.054f,5.94f,14,.005f,Axle,0);
            drive.AddSimpleBox(new Vector3(0,.053f,0),new Vector3(5.91f,.006f,.014f),Quaternion.identity,1);
            rail.AddBeveledBox(new Vector3(.36f,0,.61f),new Vector3(5.98f,.06f,.06f),.006f,null,0);
            for(int i=0;i<12;i++)
            {
                float x=Mathf.Lerp(-2.3f,3.05f,i/11f);
                body.AddBeveledCylinder(new Vector3(x,.779f,.5f),.069f,.05f,12,.003f,null,1);
                body.AddBeveledCylinder(new Vector3(x,.969f,.5f),.052f,.25f,12,.008f,null,3);
                body.AddBeveledBox(new Vector3(x,1.75f,.50f),new Vector3(.067f,.18f,.12f),.005f,null,2);
                drive.AddBeveledCylinder(new Vector3(x-.375f,0,0),.061f,.11f,14,.005f,Axle,1);
                path.AddSweptTube(new[]{new Vector3(x,1.1f,.5f),new Vector3(x-.04f,1.26f,.53f),
                    new Vector3(x,1.41f,.5f),new Vector3(x,1.60f,.57f)},new[]{.004f,.005f,.005f,.006f},6);
                rail.AddSimpleBox(new Vector3(x,0,.568f),new Vector3(.033f,.034f,.068f),Quaternion.identity,1);
                rail.AddLathe(new[]{new Vector2(.062f,.02f),new Vector2(.082f,.02f),new Vector2(.082f,.041f),
                    new Vector2(.062f,.041f),new Vector2(.062f,.02f)},14,new Vector3(x,0,.5f),Quaternion.identity,1);
            }
            for(int i=0;i<7;i++)
            {
                float x=-2.17f+i*.84f;
                body.AddBeveledBox(new Vector3(x,.48f,.47f),new Vector3(.825f,.38f,.18f),.009f,null,4);
                for(int j=0;j<4;j++) body.AddSimpleBox(new Vector3(x+.14f,.41f+j*.042f,.562f),
                    new Vector3(.29f,.012f,.008f),Quaternion.identity,0);
            }
            Kit.AttachMesh(group,Sub,"RearFrame",body.BuildMesh("RearFrame"),
                new[]{m.castIron,m.machinedSteel,m.accentTeal,m.rovingCream,m.housingWhite},false);
            Kit.AttachMesh(group,Sub,"RearRoving",path.BuildMesh("RearRoving"),new[]{m.rovingCream},false,false);
            hero.rearRingRail=Kit.AttachMesh(group,Sub,"RearRings",rail.BuildMesh("RearRings"),
                new[]{m.accentTeal,m.machinedSteel},false,false).transform;
            hero.rearRingRail.localPosition=Vector3.up*.89f;
            hero.rearDraft=Kit.AttachMesh(group,Sub,"RearRoll",drive.BuildMesh("RearRoll"),
                new[]{m.machinedSteel,m.rubber},false,false).transform;
            hero.rearDraft.localPosition=new Vector3(.375f,1.60f,.515f);
            if(PrefabUtility.IsPartOfPrefabInstance(hero)) PrefabUtility.RecordPrefabInstancePropertyModifications(hero);
        }

        static void Cabinet(Transform chassis, Kit.MaterialSet m)
        {
            if(chassis.Find("ServiceCabinet")) return;
            var group=Group(chassis,"ServiceCabinet");
            var kit=new TrainAR_MeshKit();
            kit.AddBeveledBox(new Vector3(3.52f,1.15f,-.624f),new Vector3(.29f,1.51f,.019f),.006f,null,0);
            kit.AddBeveledBox(new Vector3(3.52f,1.15f,-.638f),new Vector3(.274f,1.49f,.016f),.005f,null,1);
            kit.AddBeveledBox(new Vector3(3.52f,1.70f,-.65f),new Vector3(.246f,.13f,.012f),.004f,null,0);
            Nameplate(group.transform,"Serial","07-02",new Vector3(3.52f,1.70f,-.66f),.066f);
            for(int j=0;j<12;j++)kit.AddSimpleBox(new Vector3(3.52f,.54f+j*.031f,-.648f),
                new Vector3(.17f,.012f,.008f),Quaternion.identity,0);
            foreach(float y in new[]{.47f,1.15f,1.80f})
                kit.AddBeveledCylinder(new Vector3(3.65f,y,-.65f),.013f,.12f,10,.002f,null,2);
            kit.AddSweptTube(new[]{new Vector3(3.44f,1.22f,-.644f),new Vector3(3.44f,1.20f,-.68f),
                new Vector3(3.44f,1.08f,-.68f),new Vector3(3.44f,1.06f,-.644f)},new[]{.012f,.012f,.012f,.012f},8,2);
            Kit.AttachMesh(group,Sub,"Tailstock",kit.BuildMesh("Tailstock"),new[]{m.blackOxide,m.panelSilver,m.machinedSteel},false);
        }

        static void Portal(Transform bridge,Kit.MaterialSet m)
        {
            if(bridge.Find("BridgeFinish"))return;
            var group=Group(bridge,"BridgeFinish");var parent=group.transform;
            var k=new TrainAR_MeshKit();
            var d=TransferPassage.End-TransferPassage.Start;
            var rot=Quaternion.LookRotation(d,Vector3.up);
            var mid=(TransferPassage.End+TransferPassage.Start)*.5f;
            var glass=bridge.Find("Link8_ST08_to_ST09_CrossHallAGV_BridgeGlassRoof_Mesh").GetComponent<MeshRenderer>();
            string glassPath=Kit.UpgradeMatDir+"/Mat_BridgeSafetyGlass.mat";
            var clear=AssetDatabase.LoadAssetAtPath<Material>(glassPath);
            if(!clear)
            {
                clear=new Material(m.acrylicGlass);
                AssetDatabase.CreateAsset(clear,glassPath);
            }
            clear.SetColor("_BaseColor",new Color(.65f,.84f,.91f,.16f));
            clear.SetFloat("_Smoothness",.82f);
            clear.SetFloat("_Metallic",.025f);
            EditorUtility.SetDirty(clear);glass.sharedMaterial=clear;

            foreach(float side in new[]{-1f,1f})
            {
                float x=59.7f+side*9.7f;
                Block(parent,"PortalJamb",new Vector3(x,6.85f,313.65f),new Vector3(.86f,11.5f,.92f),Quaternion.identity);
                Block(parent,"CrashGuard",new Vector3(x,1.95f,313.53f),new Vector3(1.06f,1.70f,1.12f),Quaternion.identity);
                k.AddBeveledBox(new Vector3(x,1.18f,313.56f),new Vector3(1.39f,.16f,1.5f),.025f,null,0);
                for(int j=0;j<4;j++)
                    k.AddBeveledBox(new Vector3(x,1.46f+j*.35f,312.959f),new Vector3(.96f,.135f,.034f),
                        .008f,Quaternion.Euler(0,0,side*12),2);
                foreach(float y in new[]{3.19f,9.4f,10.98f})
                {
                    k.AddBeveledBox(new Vector3(x,y,313.135f),new Vector3(1.02f,.30f,.16f),.018f,null,0);
                    foreach(float s in new[]{-.34f,.34f})
                        k.AddBeveledCylinder(new Vector3(x+s,y,313.033f),.069f,.066f,6,.008f,Face,1);
                }
                k.AddBeveledCylinder(new Vector3(x,10.91f,314.81f),.42f,1.11f,24,.045f,Axle,0);
                k.AddBeveledBox(new Vector3(x,10.83f,314.66f),new Vector3(1.04f,1.12f,.89f),.055f,null,1);
                k.AddBeveledBox(new Vector3(x,4.45f,313.06f),new Vector3(.59f,.97f,.28f),.028f,null,1);
                for(int j=0;j<3;j++)k.AddBeveledCylinder(new Vector3(x,4.16f+j*.27f,312.888f),.087f,.10f,14,.01f,Face,j==2?4:2);
                // 斜坡护栏从门洞外开始
                var sideCenter=mid+Vector3.right*(side*10.35f);
                Block(parent,"GlassAndRail",sideCenter+Vector3.up*4.97f,new Vector3(.48f,10.1f,d.magnitude+.46f),rot);
                for(int j=0;j<9;j++)
                {
                    var p=Vector3.Lerp(TransferPassage.Start,TransferPassage.End,j/8f)+Vector3.right*(side*10.27f);
                    k.AddBeveledBox(p+Vector3.up*5,new Vector3(.18f,9.62f,.20f),.022f,null,0);
                    k.AddSimpleBox(p+new Vector3(-side*.098f,5,0),new Vector3(.025f,9.5f,.077f),Quaternion.identity,2);
                    k.AddBeveledBox(p+new Vector3(-side*.21f,1.02f,0),new Vector3(.119f,1.26f,.12f),.012f,null,0);
                }
                foreach(float h in new[]{.65f,1.64f,8.99f})
                    k.AddBeveledBox(sideCenter+new Vector3(-side*.29f,h,0),new Vector3(.124f,.11f,d.magnitude),
                        .021f,rot,h==1.64f?3:0);
            }
            k.AddBeveledCylinder(new Vector3(59.7f,10.98f,314.94f),.24f,18.33f,22,.022f,Axle,1);
            // 门洞侧墙与中柱占据实际边界
            foreach(var range in new[]{new Vector2(47.4f,48.1f),new Vector2(53.11f,57.83f),new Vector2(62.85f,68.6f)})
            {
                var center=new Vector3((range.x+range.y)*.5f,6.67f,346.48f);
                var size=new Vector3(range.y-range.x,5.74f,.32f);
                Block(parent,"DoorReturn",center,size,Quaternion.identity);
                k.AddBeveledBox(center,size,.025f,null,0);
                for(int i=0;i<6;i++)
                    k.AddSimpleBox(center+new Vector3(0,-2.54f+.94f*i,-.17f),new Vector3(size.x-.06f,.025f,.024f),Quaternion.identity,1);
            }
            // 伸缩缝和浅浮雕防滑纹
            for(int i=1;i<8;i++)
            {
                var p=Vector3.Lerp(TransferPassage.Start,TransferPassage.End,i/8f);
                k.AddSimpleBox(p+Vector3.up*.006f,new Vector3(20.1f,.008f,.047f),rot,2);
            }
            for(int i=0;i<126;i++)
            {
                var p=Vector3.Lerp(TransferPassage.Start,TransferPassage.End,(i+.5f)/126);
                foreach(float x in new[]{-9.51f,9.51f})
                    k.AddSimpleBox(p+new Vector3(x,.012f,0),new Vector3(.63f,.013f,.054f),rot*Quaternion.Euler(0,i%2==0?24:-24,0),1);
            }
            Kit.AttachMesh(group,Sub,"BridgeJoinery",k.BuildMesh("BridgeJoinery"),
                new[]{m.castIron,m.machinedSteel,m.rubber,m.safetyYellow,m.ledGreen},false);
        }

        static void Inspection(Transform unit,Kit.MaterialSet m)
        {
            var frame=unit.Find("02_AIVisionTunnel");
            if(frame.Find("CameraFixtures"))return;
            var group=Group(frame,"CameraFixtures");
            var k=new TrainAR_MeshKit();
            foreach(float z in new[]{-3.65f,-2.75f})
            {
                k.AddBeveledBox(new Vector3(0,2.03f,z),new Vector3(1.21f,.058f,.116f),.007f,null,0);
                foreach(float x in new[]{-.34f,.34f})
                {
                    k.AddBeveledCylinder(new Vector3(x,1.983f,z),.042f,.045f,14,.004f,null,1);
                    k.AddBeveledCylinder(new Vector3(x,1.714f,z),.051f,.012f,18,.002f,null,2);
                    k.AddSweptTube(new[]{new Vector3(x,1.884f,z+.06f),new Vector3(x,1.924f,z+.164f),
                        new Vector3(x,2.003f,z+.184f),new Vector3(.63f,2.003f,z+.184f)},new[]{.012f,.012f,.012f,.012f},8,2);
                }
            }
            k.AddBeveledBox(new Vector3(.88f,1.15f,-3.77f),new Vector3(.18f,.64f,.54f),.018f,null,0);
            k.AddBeveledBox(new Vector3(.974f,1.21f,-3.77f),new Vector3(.013f,.31f,.39f),.005f,null,2);
            k.AddSweptTube(new[]{new Vector3(.86f,.84f,-3.81f),new Vector3(.86f,.65f,-3.81f),
                new Vector3(.86f,.61f,-3.92f),new Vector3(.86f,.61f,-4.33f),new Vector3(.74f,.61f,-4.41f)},
                new[]{.023f,.023f,.023f,.023f,.023f},10,2);
            Kit.AttachMesh(group,Sub,"VisionBrackets",k.BuildMesh("VisionBrackets"),new[]{m.panelSilver,m.machinedSteel,m.blackOxide},false);
            var infeed=Group(unit.Find("01_InfeedConveyor"),"OpticalGates");
            var rollers=new TrainAR_MeshKit();
            for(int i=0;i<15;i++)
                rollers.AddBeveledCylinder(new Vector3(0,.693f,Mathf.Lerp(-9.3f,-.4f,(i+.5f)/15)),.024f,.74f,14,.002f,Axle,0);
            foreach(float sign in new[]{-1,1})
            {
                rollers.AddBeveledCylinder(new Vector3(sign*.47f,.94f,-5.05f),.031f,.028f,14,.002f,Axle,1);
                rollers.AddSweptTube(new[]{new Vector3(sign*.561f,.94f,-5.05f),new Vector3(sign*.605f,.89f,-5.05f),
                    new Vector3(sign*.605f,.63f,-5.05f),new Vector3(sign*.53f,.59f,-5.05f)},new[]{.011f,.011f,.011f,.011f},8,2);
            }
            Kit.AttachMesh(infeed,Sub,"InfeedGuides",rollers.BuildMesh("InfeedGuides"),new[]{m.machinedSteel,m.ledGreen,m.rubber},false,false);
        }

        static void Racks(Transform root,Kit.MaterialSet m)
        {
            if(root.Find("RackHardware"))return;
            var group=Group(root,"RackHardware");
            var mk=new TrainAR_MeshKit(); int row=0;
            foreach(float x in new[]{-2.2f,2.2f,-5.7f,5.7f})
            {
                char code=(char)('A'+row++);
                for(int level=0;level<4;level++)
                {
                    float y=.32f+level*.76f;
                    mk.AddBeveledBox(new Vector3(x,y,2.13f),new Vector3(.48f,.15f,.037f),.008f,null,0);
                    Nameplate(group.transform,$"Label_{code}_{level}",$"{code}-01-{level+1:00}",new Vector3(x,y,2.102f),.089f);
                    for(int j=0;j<6;j++)foreach(float side in new[]{-.68f,.68f})
                    {
                        var p=new Vector3(x+side,y,2.139f+2*j);
                        mk.AddSimpleBox(p,new Vector3(.124f,.21f,.024f),Quaternion.identity,1);
                        foreach(float sy in new[]{-.063f,.063f})
                            mk.AddBeveledCylinder(p+new Vector3(0,sy,-.019f),.019f,.017f,6,.002f,Face,2);
                    }
                }
            }
            Kit.AttachMesh(group,Sub,"RackClips",mk.BuildMesh("RackClips"),new[]{m.blackOxide,m.safetyYellow,m.machinedSteel},false,false);
        }
    }
}
