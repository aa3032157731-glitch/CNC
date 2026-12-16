using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>按复位键返回旧仓储场景的预设位置。</summary>
public class R_Home : MonoBehaviour
{
    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.R))
        {
            gameObject.transform.position = new Vector3(40, 8, 380);
        }
    }

}
