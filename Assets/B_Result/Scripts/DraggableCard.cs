using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 목록과 슬롯 사이를 드래그로 옮기는 장면 카드. 클릭하면 Clicked를 알린다.
[RequireComponent(typeof(CanvasGroup))]
public class DraggableCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    public Image image;
    public TMP_Text titleText;

    public SceneCardData Data { get; private set; }
    public event Action<DraggableCard> Clicked;

    Transform home; // 슬롯 밖에 놓으면 돌아갈 카드 목록
    CardSlot slot;
    RectTransform dragLayer;

    // 카드 내용을 채운다. 이때의 부모를 돌아갈 목록으로 기억한다.
    public void Bind(SceneCardData data)
    {
        Data = data;
        home = transform.parent;
        titleText.text = data.title;
        if (data.image == null) return;
        image.sprite = data.image;
        image.color = Color.white;
        image.SetNativeSize();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        LeaveSlot();
        dragLayer = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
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
        GetComponent<CanvasGroup>().blocksRaycasts = true;
        if (slot == null) ReturnHome();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!eventData.dragging) Clicked?.Invoke(this);
    }

    // 슬롯 가운데에 놓는다. CardSlot이 부른다.
    public void PlaceIn(CardSlot target)
    {
        slot = target;
        transform.SetParent(target.transform, false);
        var rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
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
