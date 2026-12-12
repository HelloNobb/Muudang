using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 픽셀아트 버튼의 누름 깊이(글자 아래 이동)와 비활성 글자 톤을 처리한다.
[RequireComponent(typeof(Button))]
public class PixelButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public RectTransform label;
    public int pressDepth = 2;

    Button button;
    TMP_Text labelText;
    Vector2 baseOffsetMin, baseOffsetMax;
    Color baseColor = Color.white;
    bool captured;
    bool pressed;
    bool lastInteractable = true;

    void Awake()
    {
        button = GetComponent<Button>();
        Capture();
    }

    void Capture()
    {
        if (captured) return;
        if (label == null)
        {
            labelText = GetComponentInChildren<TMP_Text>();
            if (labelText != null) label = labelText.rectTransform;
        }
        else labelText = label.GetComponent<TMP_Text>();

        if (label != null)
        {
            baseOffsetMin = label.offsetMin;
            baseOffsetMax = label.offsetMax;
        }
        if (labelText != null) baseColor = labelText.color;
        captured = true;
    }

    void OnEnable()
    {
        Capture();
        SetPressed(false);
        ApplyInteractable(button != null && button.interactable);
    }

    void OnDisable()
    {
        SetPressed(false);
    }

    void Update()
    {
        if (button == null) return;
        if (button.interactable != lastInteractable) ApplyInteractable(button.interactable);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && button != null && button.interactable)
            SetPressed(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        SetPressed(false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetPressed(false);
    }

    void SetPressed(bool on)
    {
        if (pressed == on) return;
        pressed = on;
        if (label == null) return;
        var shift = on ? new Vector2(0f, -pressDepth) : Vector2.zero;
        label.offsetMin = baseOffsetMin + shift;
        label.offsetMax = baseOffsetMax + shift;
    }

    void ApplyInteractable(bool interactable)
    {
        lastInteractable = interactable;
        if (!interactable) SetPressed(false);
        if (labelText == null) return;
        labelText.color = interactable ? baseColor : new Color(baseColor.r, baseColor.g, baseColor.b, 0.55f);
    }
}
