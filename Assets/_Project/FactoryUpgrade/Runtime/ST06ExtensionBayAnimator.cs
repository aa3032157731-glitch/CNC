using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>只复制粗纱主机的机械姿态，不参与供料、产量、实训和物流调度。</summary>
    public sealed class ST06ExtensionBayAnimator : MonoBehaviour
    {
        public ST06_RovingFrameAnimator source;
        public Transform[] suspendedFlyers, rovingPackages, draftingRollers, headstockGears;
        public Transform bobbinRailMover, dofferArmMover;
        public DynamicCutawayCanRig[] creelCanRigs;
        public GameObject solidDoors;
        public Renderer green, amber, red;
        private MaterialPropertyBlock _lamp;

        private void Start()
        {
            if (!source) source = FindObjectOfType<ST06_RovingFrameAnimator>();
            _lamp = new MaterialPropertyBlock();
        }

        private static void CopyRotations(Transform[] driver, Transform[] driven)
        {
            for (int i = 0; i < driven.Length; ++i)
                driven[i].localRotation = driver[i].localRotation;
        }

        private void CopyLamp(Renderer from, Renderer to)
        {
            from.GetPropertyBlock(_lamp);
            to.SetPropertyBlock(_lamp);
        }

        // 主机在 Update 中完成牵伸、加捻和集体落纱。直接读取其最终姿态，暂停和调速时不会漂移。
        private void LateUpdate()
        {
            if (!source) return;
            CopyRotations(source.suspendedFlyers, suspendedFlyers);
            CopyRotations(source.draftingRollers, draftingRollers);
            CopyRotations(source.headstockGears, headstockGears);
            CopyRotations(source.rovingPackages, rovingPackages);
            for (int i = 0; i < rovingPackages.Length; ++i)
                rovingPackages[i].localScale = source.rovingPackages[i].localScale;
            bobbinRailMover.localPosition = source.bobbinRailMover.localPosition;
            dofferArmMover.localRotation = source.dofferArmMover.localRotation;
            ST06_RovingFrameAnimator.SetCreelLevels(creelCanRigs, source.inputSupplyLevel);
            bool closed = source.CurrentViewMode == TrainARViewMode.Solid;
            if (solidDoors.activeSelf != closed) solidDoors.SetActive(closed);
            CopyLamp(source.beaconGreenRenderer, green);
            CopyLamp(source.beaconAmberRenderer, amber);
            CopyLamp(source.beaconRedRenderer, red);
        }
    }
}
