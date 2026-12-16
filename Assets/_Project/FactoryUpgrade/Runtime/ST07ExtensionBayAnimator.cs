using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>三个机段使用同一组零件和同一台主机的传动状态。侧段不注册工位或产量。</summary>
    public sealed class ST07ExtensionBayAnimator : MonoBehaviour
    {
        public ST07_RingSpinningAnimator source;
        public Transform[] spindles, copBuilds, yarnBalloons, creelRovingBobbins, draftingRollers, headstockGears;
        public Transform ringRailMover, rearRingRail, rearDraft, overheadCleanerTrolley;
        public Renderer green, amber, red;
        public Light beacon;
        public GameObject solidGuard;
        MaterialPropertyBlock _lens;

        public void BindParts(ST07_RingSpinningAnimator template)
        {
            spindles = template.spindles;
            copBuilds = template.copBuilds;
            yarnBalloons = template.yarnBalloons;
            creelRovingBobbins = template.creelRovingBobbins;
            draftingRollers = template.draftingRollers;
            headstockGears = template.headstockGears;
            ringRailMover = template.ringRailMover;
            rearRingRail = template.rearRingRail;
            rearDraft = template.rearDraft;
            overheadCleanerTrolley = template.overheadCleanerTrolley;
            green = template.beaconGreenRenderer;
            amber = template.beaconAmberRenderer;
            red = template.beaconRedRenderer;
            beacon = template.beaconGlowLight;
            solidGuard = template.transform.Find("00B_SolidFrontGuard").gameObject;
        }

        void CopyLens(Renderer src, Renderer dst)
        {
            if (!src || !dst) return;
            if (_lens == null) _lens = new MaterialPropertyBlock();
            src.GetPropertyBlock(_lens);
            dst.SetPropertyBlock(_lens);
        }

        static void Mirror(Transform[] from, Transform[] to, bool scale = false)
        {
            for (int i = 0; i < to.Length; i++)
            {
                if (scale) to[i].localScale = from[i].localScale;
                else to[i].localRotation = from[i].localRotation;
            }
        }

        void LateUpdate()
        {
            if (!source) return;
            bool closed=source.CurrentViewMode==CNC.TrainAR.TrainARViewMode.Solid;
            if (solidGuard.activeSelf != closed) solidGuard.SetActive(closed);
            ringRailMover.SetLocalPositionAndRotation(source.ringRailMover.localPosition,source.ringRailMover.localRotation);
            overheadCleanerTrolley.localPosition = source.overheadCleanerTrolley.localPosition;
            rearRingRail.localPosition = source.rearRingRail.localPosition;
            rearDraft.localRotation = source.rearDraft.localRotation;
            Mirror(source.spindles,spindles);
            Mirror(source.copBuilds,copBuilds,true);
            Mirror(source.creelRovingBobbins,creelRovingBobbins,true);
            Mirror(source.draftingRollers,draftingRollers);
            Mirror(source.headstockGears,headstockGears);
            for (int i=0;i<yarnBalloons.Length;i++)
            {
                var target=yarnBalloons[i];
                var src=source.yarnBalloons[i];
                if (target.gameObject.activeSelf!=src.gameObject.activeSelf)
                    target.gameObject.SetActive(src.gameObject.activeSelf);
                if (!src.gameObject.activeSelf) continue;
                target.localRotation=src.localRotation;
                target.localScale=src.localScale;
            }
            CopyLens(source.beaconGreenRenderer,green);
            CopyLens(source.beaconAmberRenderer,amber);
            CopyLens(source.beaconRedRenderer,red);
            if (beacon && source.beaconGlowLight)
            {
                beacon.color=source.beaconGlowLight.color;
                beacon.intensity=source.beaconGlowLight.intensity;
                beacon.enabled=source.beaconGlowLight.enabled;
            }
        }
    }
}
