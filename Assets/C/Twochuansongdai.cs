using UnityEngine;

/// <summary>沿局部下方向输送符合标签的物料。</summary>
public class Twochuansongdai : MonoBehaviour
{
    public float speed;

    private void OnCollisionStay(Collision collision)
    {
        // 仅移动物料，防止把漫游角色推入地面
        string t = collision.transform.tag;
        if (t != "Juan" && t != "Qualified" && t != "Unqualified")
            return;

        var sim = CNC.DigitalTwin.SimulationState.Instance;
        float mult = (sim != null) ? (sim.isRunning ? sim.simSpeed : 0f) : 1f;
        if (mult <= 0f) return;

        collision.transform.Translate(Vector3.down * speed * mult * Time.deltaTime);
    }
}
