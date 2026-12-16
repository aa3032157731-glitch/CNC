using UnityEngine;

/// <summary>按全厂倍速沿局部横向输送卷料。</summary>
public class Chuansongdai : MonoBehaviour
{
    public float speed;

    private void OnCollisionStay(Collision collision)
    {
        // 只输送卷料，避免推动漫游角色
        string t = collision.transform.tag;
        if (t != "Juan" && t != "Qualified" && t != "Unqualified")
            return;

        var sim = CNC.DigitalTwin.SimulationState.Instance;
        float mult = (sim != null) ? (sim.isRunning ? sim.simSpeed : 0f) : 1f;
        if (mult <= 0f) return;

        collision.transform.Translate(Vector3.right * speed * mult * Time.deltaTime);
    }
}
