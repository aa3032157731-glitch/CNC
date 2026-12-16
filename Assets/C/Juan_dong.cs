using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>输送开关打开时沿传送方向移动棉卷。</summary>
public class Juan_dong : MonoBehaviour
{
    public float speed;
    public static bool b = true;
    private void OnTriggerStay(Collider other)
    {
        if(b)
        {
            if (other.transform.tag == "Juan")
            {
                other.transform.Translate(-transform.forward * speed * Time.deltaTime);
            }
        }


    }

}
