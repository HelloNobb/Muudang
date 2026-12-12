using UnityEngine;
using UnityEngine.EventSystems;

// 카드 한 장을 드롭으로 받는 슬롯.
public class CardSlot : MonoBehaviour, IDropHandler
{
    public DraggableCard Card { get; private set; }

    // 이미 카드가 있으면 그 카드를 목록으로 돌려보내고 새 카드를 받는다.
    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null || !eventData.pointerDrag.TryGetComponent(out DraggableCard card)) return;
        if (Card != null) Card.ReturnHome();
        Card = card;
        card.PlaceIn(this);
    }

    // 카드가 빠져나갈 때 DraggableCard가 부른다.
    public void Clear()
    {
        Card = null;
    }
}
