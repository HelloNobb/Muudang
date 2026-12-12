using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 목록과 슬롯 사이를 드래그로 옮기는 장면 카드. 클릭·호버를 알린다.
[RequireComponent(typeof(CanvasGroup))]
public class DraggableCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Image image;
    public TMP_Text titleText;

    public SceneCardData Data { get; private set; }
    public bool InSlot => slot != null;
    public event Action<DraggableCard> Clicked;
    public event Action<DraggableCard> RightClicked;
    public event Action<DraggableCard> Hovered;
    public event Action<DraggableCard> Unhovered;

    Transform home; // 슬롯 밖에 놓으면 돌아갈 카드 목록
    CardSlot slot;
    RectTransform dragLayer;
    bool dragging;
    bool hovered;
    float popTimer;

    void Update()
    {
        float targetScale = dragging ? 1.06f : hovered ? 1.04f : 1f;
        if (popTimer > 0f)
        {
            popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);
            float t = popTimer / 0.16f;
            float pop = 1f + 0.14f * Mathf.Sin(t * Mathf.PI);
            transform.localScale = Vector3.one * pop;
            return;
        }
        float current = transform.localScale.x;
        if (!Mathf.Approximately(current, targetScale))
        {
            float next = Mathf.MoveTowards(current, targetScale, Time.deltaTime * 6f);
            transform.localScale = Vector3.one * next;
        }
    }

    // 카드 내용을 채운다. 이때의 부모를 돌아갈 목록으로 기억한다.
    public void Bind(SceneCardData data, Sprite picture)
    {
        Data = data;
        home = transform.parent;
        titleText.text = data.title;
        if (picture == null) return;
        image.sprite = picture;
        image.color = Color.white;
        image.SetNativeSize();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = true;
        Unhovered?.Invoke(this);
        LeaveSlot();
        var stage = GetComponentInParent<PixelStage>();
        dragLayer = (RectTransform)(stage != null ? stage.transform : GetComponentInParent<Canvas>().rootCanvas.transform);
        transform.SetParent(dragLayer, true); // 다른 UI 위에 그려지게 한다.
        GetComponent<CanvasGroup>().blocksRaycasts = false; // 아래에 있는 슬롯이 드롭을 받게 한다.
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                dragLayer, eventData.position, eventData.pressEventCamera, out Vector3 position))
            transform.position = position;
    }

    // 슬롯의 OnDrop이 먼저 불린다. 슬롯이 받지 않았으면 목록으로 돌아간다.
    public void OnEndDrag(PointerEventData eventData)
    {
        dragging = false;
        GetComponent<CanvasGroup>().blocksRaycasts = true;
        if (slot == null) ReturnHome();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging) return;
        if (eventData.button == PointerEventData.InputButton.Right) RightClicked?.Invoke(this);
        else if (eventData.button == PointerEventData.InputButton.Left) Clicked?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (!dragging) Hovered?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        Unhovered?.Invoke(this);
    }

    void OnDisable()
    {
        dragging = false;
        hovered = false;
        popTimer = 0f;
        transform.localScale = Vector3.one;
        Unhovered?.Invoke(this);
    }

    // 슬롯 가운데에 놓는다. CardSlot이 부른다.
    public void PlaceIn(CardSlot target)
    {
        slot = target;
        transform.SetParent(target.transform, false);
        var rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        popTimer = 0.16f;
    }

    // 슬롯에서 빠져 카드 목록으로 돌아간다.
    public void ReturnHome()
    {
        LeaveSlot();
        transform.SetParent(home, false);
    }

    void LeaveSlot()
    {
        if (slot != null) slot.Clear();
        slot = null;
    }
}
