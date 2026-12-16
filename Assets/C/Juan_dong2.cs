using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>根据触发区占用情况启停旧输送线。</summary>
public class Juan_dong2 : MonoBehaviour
{

    private void OnTriggerStay(Collider other)
    {
        Juan_dong.b = false;
    }
    private void OnTriggerExit(Collider other)
    {
        Juan_dong.b = true;
    }
}
