using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>离散批次的生产端。成筒或满载后允许取货，收到取货确认才开始下一批。</summary>
    public interface IMaterialBatchProducer
    {
        float OutputFillProgress { get; }
        bool IsBatchReadyForPickup { get; }
        Vector3 GetOutputTransferWorldPos();
        void NotifyBatchPickedUp();
    }

    /// <summary>离散批次的消费端。转运设备抵达并卸货后通知本机补料。</summary>
    public interface IMaterialBatchConsumer
    {
        float InputSupplyLevel { get; }
        Vector3 GetInputTransferWorldPos();
        void ReceiveReplenishedBatch();
    }

    /// <summary>按同一装填比例驱动条筒弹簧、托板和棉条堆，保证剖视时三者位置一致。</summary>
    [System.Serializable]
    public struct DynamicCutawayCanRig
    {
        public Transform root;
        public Transform springTransform;
        public Transform followerPlate;
        public Transform coilStack;
        public float canHeight;

        public void ApplyFill(float fill01)
        {
            float f = Mathf.Clamp01(fill01);
            float h = canHeight > 0.1f ? canHeight : 0.96f;

            // 空筒时弹簧伸长，满筒时托板下降。以筒高比例估算位移，非弹簧受力求解
            float minPlateY = h * 0.21f;
            float maxPlateY = h * 0.80f;
            float plateY = Mathf.Lerp(maxPlateY, minPlateY, f);
            float springBaseY = 0.09f;
            float springHeight = Mathf.Max(0.06f, plateY - springBaseY - 0.015f);

            if (springTransform != null)
            {
                springTransform.localPosition = new Vector3(0f, springBaseY, 0f);
                springTransform.localScale = new Vector3(1f, springHeight / 0.50f, 1f);
            }
            if (followerPlate != null)
            {
                followerPlate.localPosition = new Vector3(0f, plateY, 0f);
            }
            if (coilStack != null)
            {
                bool showCoils = f > 0.03f;
                if (coilStack.gameObject.activeSelf != showCoils)
                    coilStack.gameObject.SetActive(showCoils);
                if (showCoils)
                {
                    float stackSpan = Mathf.Max(0.05f, (h - 0.04f) - (plateY + 0.02f));
                    coilStack.localPosition = new Vector3(0f, plateY + 0.02f, 0f);
                    // 棉条网格局部高度为 1，缩放值直接取托板至筒口的净高
                    coilStack.localScale = new Vector3(1f, stackSpan, 1f);
                }
            }
        }
    }
}
