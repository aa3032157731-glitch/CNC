using System.Collections.Generic;
using System.IO;
using CNC.DigitalTwin;
using CNC.FactoryUpgrade;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UI = CNC.DigitalTwin.IndustrialUITheme;
using UIImage = UnityEngine.UI.Image;

namespace CNC.EditorTools
{
    /// <summary>已保存场景与新建场景共用的工业界面布局步骤。</summary>
    public static class IndustrialConsoleBuilder
    {
        const string Folder = "Assets/_Project/UI/Sprites/Industrial";
        static readonly Dictionary<string, Sprite> Styles = new Dictionary<string, Sprite>();
        static readonly Vector2 TL = new Vector2(0,1), TC = new Vector2(.5f,1), TR = Vector2.one;

        static Sprite Slice(string name, Color fill, bool indicator = false)
        {
            string path = Folder + "/" + name + ".png";
            var tex = new Texture2D(24,24,TextureFormat.RGBA32,false);
            const float r = UI.Radius;
            for(int y=0;y<24;y++) for(int x=0;x<24;x++)
            {
                var delta = new Vector2(Mathf.Max(0,Mathf.Abs(x-11.5f)-12+r),Mathf.Max(0,Mathf.Abs(y-11.5f)-12+r));
                Color col = indicator && y<3 ? UI.Accent : fill;
                col.a = Mathf.Clamp01(r + .5f - delta.magnitude);
                tex.SetPixel(x,y,col);
            }
            tex.Apply();
            var data = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if (!File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path),data))
            {
                File.WriteAllBytes(path,data);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = new Vector4(6,6,6,6);
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void Palette()
        {
            if(Styles.Count != 0 && Styles["va_card_glass"]) return;
            if(!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Project/UI/Sprites","Industrial");
            void Set(Sprite sp, params string[] names) { foreach(var n in names) Styles[n]=sp; }
            Set(Slice("Surface", UI.Surface), "va_card_glass","va_teach_card","va_world_pill","va_pill_glass");
            Set(Slice("Control", UI.Raised), "va_pill_idle","va_circle_btn","va_subcard","va_teach_diagram_bg","va_teach_step_idle");
            Set(Slice("Quiet", UI.Background), "va_pill_ghost");
            Set(Slice("Selected",UI.Selected,true), "va_pill_active_sky","va_cta_sky","va_teach_step_active");
            Set(Slice("Primary",UI.Accent), "va_pill_active_white","va_cta_white");
            Set(Slice("Ready",UI.SuccessSurface), "va_pill_green","va_teach_step_done");
            Set(Slice("Stop",UI.DangerSurface), "va_pill_danger");
            Set(Slice("Mask",Color.white), "va_slot_tile","va_bar_pill");
        }

        public static void Rebind(Component component)
        {
            if(!component) return;
            Palette();
            var obj=new SerializedObject(component);
            var prop=obj.GetIterator();
            bool enterChildren = true;
            while(prop.NextVisible(enterChildren))
            {
                enterChildren = false;
                if(prop.propertyType != SerializedPropertyType.ObjectReference || !(prop.objectReferenceValue is Sprite sp)) continue;
                if(Styles.TryGetValue(sp.name,out var replacement)) prop.objectReferenceValue=replacement;
            }
            obj.ApplyModifiedPropertiesWithoutUndo();
        }

        static RectTransform Place(Transform t,Vector2 anchor,float x,float y,float w,float h)
        {
            var rt=(RectTransform)t;
            rt.anchorMin=rt.anchorMax=rt.pivot=anchor;
            rt.sizeDelta=new Vector2(w,h);
            rt.anchoredPosition=new Vector2(x,y);
            return rt;
        }

        static UIImage Shape(Transform parent,string name,Color color)
        {
            Transform tr=parent.Find(name);
            if(!tr)
            {
                tr=new GameObject(name,typeof(RectTransform),typeof(UIImage)).transform;
                tr.SetParent(parent,false);
                tr.gameObject.layer=parent.gameObject.layer;
            }
            var img=tr.GetComponent<UIImage>();
            img.color=color;img.raycastTarget=false;
            return img;
        }

        static void Band(Transform parent,string name,bool top,int height)
        {
            var bar=Shape(parent,name,UI.Background);
            var rt=bar.rectTransform;
            rt.anchorMin=top?TL:Vector2.zero;
            rt.anchorMax=top?TR:Vector2.right;
            rt.pivot=new Vector2(.5f,top?1:0);
            rt.sizeDelta=new Vector2(0,height);
            rt.anchoredPosition=Vector2.zero;
            rt.SetAsFirstSibling();
            var rule=Shape(rt,"Rule",UI.Rule).rectTransform;
            rule.anchorMin=top?Vector2.zero:TL;rule.anchorMax=top?Vector2.right:TR;
            rule.sizeDelta=Vector2.up;rule.anchoredPosition=Vector2.zero;
        }

        static void Label(Button btn,string text,int size=UI.Label)
        {
            var tmp=btn.GetComponentInChildren<TextMeshProUGUI>(true);
            tmp.text=text;tmp.fontSize=size;tmp.color=UI.Text;
            tmp.enableWordWrapping=false;tmp.alignment=TextAlignmentOptions.Center;
            tmp.rectTransform.offsetMin=tmp.rectTransform.offsetMax=Vector2.zero;
        }

        static void Restyle(Component root)
        {
            Palette();
            Rebind(root);
            foreach(var img in root.GetComponentsInChildren<UIImage>(true))
                if(img.sprite && Styles.TryGetValue(img.sprite.name,out var sp))
                {
                    img.sprite=sp;
                    if(img.type!=UIImage.Type.Filled) img.type=UIImage.Type.Sliced;
                }
            foreach(var btn in root.GetComponentsInChildren<Button>(true)) UI.ButtonFeedback(btn);
        }

        public static void Launch(StartScreenController start)
        {
            Restyle(start);
            var root=start.btnEnterDashboard.transform.parent;
            var title=root.Find("MainTitle").GetComponent<TextMeshProUGUI>();
            title.text="棉纺智能工厂";title.fontSize=42;
            title.overflowMode=TextOverflowModes.Overflow;
            Place(title.transform,TC,0,-71,772,72);
            var sub=root.Find("SubTitle").GetComponent<TextMeshProUGUI>();
            sub.text="三维数字孪生与工艺实训平台";sub.fontSize=20;sub.color=UI.Secondary;
            root.Find("EyebrowPill/EyebrowTxt").GetComponent<TextMeshProUGUI>().text="纺纱产线     /     09 道工序";
            root.Find("Feature_2/T").GetComponent<TextMeshProUGUI>().text="智能仓储";
            root.Find("Feature_2/D").GetComponent<TextMeshProUGUI>().text="视觉分拣  /  立体库货位追踪";
            foreach(var t in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                if(t.name=="D") t.fontSize=14;
            var brand=start.transform.Find("TopBrandPill/TopLabel");
            if(brand) brand.GetComponent<TextMeshProUGUI>().text="SMART TEXTILE FACTORY     /     DIGITAL TWIN";
            Label(start.btnEnterDashboard,"进入产线监控",19);
            start.btnEnterDashboard.GetComponentInChildren<TextMeshProUGUI>().color=UI.Background;
            Label(start.btnEnterTeaching,"进入工艺实训",19);
            Place(Shape(root,"IndexRule",UI.Accent).transform,TC,0,-20,42,3);
        }

        public static void Factory(DigitalTwinHUD h)
        {
            Restyle(h);
            Rebind(Object.FindObjectOfType<UnifiedSingleMachineHUD>(true));
            Rebind(Object.FindObjectOfType<BatchJourneyController>(true));
            h.colorSky=h.colorSlotOn=UI.Accent;h.colorSlotOff=UI.Rule;h.colorMutedText=UI.Secondary;
            h.colorMint=UI.Normal;h.colorAmber=UI.Warning;h.colorDarkOnWhite=UI.Background;
            var root=h.hudMainContainer.transform;
            var left=root.Find("TopLeftPill");var mid=root.Find("TopCenterPill");var right=root.Find("TopRightPill");
            Band(root,"Navigation",true,68);
            Band(root,"ProcessRail",false,72);
            Place(left,TL,UI.Gap,-8,365,52);
            Place(mid,TC,-22,-8,798,52);
            Place(right,TR,-12,-8,448,52);
            foreach(var part in new[]{left,mid,right}) part.GetComponent<UIImage>().enabled=false;
            left.Find("BrandTitle").GetComponent<TextMeshProUGUI>().fontSize=UI.Heading;
            h.statusSummaryText.fontSize=15;
            Place(h.clockText.transform,TL,0,0,94,52);
            var tools=new[]{h.btnToggleMarkers,h.btnToggleHud,h.btnOpenSettings,h.btnOpenHelp,h.btnReturnHome,h.btnRequestQuit};
            var words=new[]{"标注","隐藏","设置","帮助","主页","退出"};
            for(int i=0;i<tools.Length;i++)
            {
                Place(tools[i].transform,TL,92+59*i,-7,54,38);
                Label(tools[i],words[i],15);
            }
            h.btnRequestQuit.GetComponentInChildren<TextMeshProUGUI>(true).color=new Color32(255,164,164,255);
            var panel=h.dashboardLeftContent.transform;
            Place(h.leftPanelRect,TL,18,-88,330,482);
            var header=panel.Find("HdrL").GetComponent<TextMeshProUGUI>();
            header.fontSize=UI.Heading;header.text="生产概览";
            header.overflowMode=TextOverflowModes.Overflow;
            Place(header.transform,TL,14,3,208,30);
            Place(Shape(panel,"HeaderKey",UI.Accent).transform,TL,0,-3,4,18);
            foreach(var tmp in new[]{h.kpiOutputText,h.kpiPassRateText,h.kpiOeeText,h.kpiWarehouseShortText})
            {
                tmp.fontSize=UI.Metric;tmp.enableWordWrapping=false;
                tmp.enableAutoSizing=true;tmp.fontSizeMin=20;tmp.fontSizeMax=UI.Metric;
            }
            h.kpiPassRateText.color=UI.Normal;h.kpiOeeText.color=UI.Accent;
            Place(h.warehouseOccupancyText.transform,TR,0,-216,98,30);
            h.warehouseOccupancyText.overflowMode=TextOverflowModes.Overflow;
            var grid=panel.Find("WhMatrix").GetComponent<GridLayoutGroup>();
            grid.cellSize=new Vector2(31,17);
            var log=panel.Find("MiniLog");
            Place(log,TL,0,-339,294,107);
            var title=panel.Find("Activity");
            if(!title){title=Object.Instantiate(header.transform,panel);title.name="Activity";}
            Place(title,TL,0,-305,294,28);
            var activity=title.GetComponent<TextMeshProUGUI>();
            activity.fontSize=16;activity.text="设备动态与告警";
            h.eventLogText.fontSize=14;h.eventLogText.lineSpacing=3;
            h.eventLogText.overflowMode=TextOverflowModes.Ellipsis;
            Place(h.fpsHintBanner.transform,TC,0,-84,704,36);
            var dock=h.bottomDockRoot.transform;
            dock.GetComponent<UIImage>().enabled=false;
            Place(dock,new Vector2(.5f,0),0,8,1520,56);
            foreach(Transform child in dock) if(child.name=="DivV") child.gameObject.SetActive(false);
            string[] stages={"抓棉","清花","梳棉","末并","精梳","粗纱","细纱","络筒","立体库"};
            for(int i=0;i<h.flowNodeButtons.Length;i++)
            {
                var btn=h.flowNodeButtons[i];
                Place(btn.transform,TL,i*121,-6,103,44);
                Label(btn,$"{i+1:00}  {stages[i]}");
                var dot=Shape(btn.transform,"State",UI.Normal);
                Place(dot.transform,TL,8,-19,4,7);
                if(i<8)Place(Shape(dock,"Join"+i,UI.Rule).transform,TL,i*121+104,-27,16,2);
            }
            Place(Shape(dock,"ControlsDivider",UI.Rule).transform,TL,1092,-9,1,38);
            Place(h.btnSimPlayPause.transform,TL,1114,-6,82,44);
            Place(h.btnSpeedCycle.transform,TL,1204,-6,66,44);
            Place(h.btnCollapseSidePanels.transform,TL,1278,-6,96,44);
            Label(h.btnCollapseSidePanels,"收起数据");
            if(h.btnBatchJourney)
            {
                Place(h.btnBatchJourney.transform,TL,1382,-6,138,44);
                Label(h.btnBatchJourney,"▶  棉旅追踪");
            }
            foreach(var marker in Object.FindObjectsOfType<WorldStationMarker>(true))
            {
                Restyle(marker);
                var box=(RectTransform)marker.transform;
                box.sizeDelta=new Vector2(228,56);
                Place(marker.statusDot.transform,TL,12,-23,9,9);
                Place(marker.codeText.transform,TL,31,0,62,56);
                marker.codeText.color=UI.Accent;marker.codeText.fontSize=16;
                Place(marker.nameText.transform,TL,97,0,124,56);
                marker.nameText.enableAutoSizing=true;marker.nameText.fontSizeMin=12;marker.nameText.fontSizeMax=18;
            }
            EditorUtility.SetDirty(h);
        }
    }
}
