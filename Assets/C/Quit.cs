using UnityEngine;

/// <summary>响应退格键并打开退出确认窗口。</summary>
public class Quit : MonoBehaviour
{
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            if (CNC.DigitalTwin.DigitalTwinHUD.Instance != null)
                CNC.DigitalTwin.DigitalTwinHUD.Instance.ShowQuitModal();
        }
    }
}
