using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>旧分拣线按合格标签把物料送往不同方向。</summary>
public class A : MonoBehaviour
{
    private void OnCollisionStay(Collision collision)
    {
        if(collision.transform.tag == "Qualified")
        {
            collision.transform.Translate(Vector3.right * 1 * Time.deltaTime);
        }
        else if (collision.transform.tag == "Unqualified")
        {
            collision.transform.Translate(Vector3.left * 1 * Time.deltaTime);
        }
    }
}
