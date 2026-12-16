using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>兼容旧入口，点击后加载构建序号为 1 的主场景。</summary>
public class Play_home : MonoBehaviour, IPointerClickHandler
{
    public GameObject obj;

    public void OnPointerClick(PointerEventData eventData)
    {
        SceneManager.LoadScene(1);
        if (obj != null) obj.SetActive(false);
    }
}
