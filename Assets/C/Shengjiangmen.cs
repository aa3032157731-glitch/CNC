using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>根据控制标志提升卷帘门并限制行程。</summary>
public class Shengjiangmen : MonoBehaviour
{
    public float speed = 1;
    private bool b = false;

    private void OnCollisionEnter(Collision collision)
    {
        b = true;
    }

    private void Update()
    {
        if (b)
        {
            if (this.transform.position.y >= 10)
            {
                speed = 0;
            }
            this.transform.Translate(Vector3.up * speed * Time.deltaTime);
        }
    }
}
