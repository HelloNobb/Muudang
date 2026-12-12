using UnityEngine;
using UnityEngine.EventSystems;

// 마우스를 올린 동안 빛을 키우고 표시(발바닥)를 보여 준다.
public class TitleHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TitleGlow[] lights;
    public GameObject mark; // 없어도 된다.

    public void OnPointerEnter(PointerEventData eventData) => Set(true);
    public void OnPointerExit(PointerEventData eventData) => Set(false);

    void Set(bool on)
    {
        foreach (TitleGlow light in lights) light.Hovered = on;
        if (mark != null) mark.SetActive(on);
    }
}
