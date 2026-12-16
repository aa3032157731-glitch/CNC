using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>回收抵达终点的旧版棉卷实例。</summary>
public class Chunchujuan : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        if(collision.transform.tag == "Juan")
            Destroy(collision.gameObject);

    }

}
