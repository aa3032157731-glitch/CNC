using UnityEngine;

/// <summary>旧版设备瞄准提示，检测到新版总览后停用提示。</summary>
public class UIMgr : MonoBehaviour
{
    public GameObject obj;

    private void Update()
    {
        // 新界面运行时让出提示控制权，旧场景仍保留射线提示
        if (CNC.DigitalTwin.DigitalTwinHUD.Instance != null)
        {
            if (obj != null && obj.activeSelf) obj.SetActive(false);
            enabled = false;
            return;
        }
        if (obj == null) return;

        RaycastHit[] r = Physics.RaycastAll(transform.position, transform.forward, 1000f, 1 << LayerMask.NameToLayer("JiQi"));
        obj.SetActive(r.Length > 0);
    }
}
