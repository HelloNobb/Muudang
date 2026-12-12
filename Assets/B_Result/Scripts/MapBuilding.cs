using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 지도 위 장소 카드. 마우스를 올리면 떠오르고, 다 조사하면 흑백에 "조사 완료" 도장이 찍힌다.
public class MapBuilding : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Button button; // 움직이지 않는 클릭 영역. 그림이 떠올라도 마우스가 벗어나지 않는다.
    public Image picture; // 그림이 없으면 흰 네모에 장소 이름을 크게 쓴다.
    public TMP_Text placeholderText;
    public GameObject nameTag;
    public TMP_Text nameText;
    public GameObject stamp;
    public Color emptyDoneColor = Color.gray; // 그림이 없는 장소를 다 조사했을 때의 흑백
    public float hoverLift = 4f;

    public LocationData Location { get; private set; }

    MapView.Place place;

    public void Setup(LocationData location, MapView.Place mapPlace, Action<LocationData> onSelect)
    {
        Location = location;
        place = mapPlace;
        nameText.text = location.displayName;
        button.onClick.AddListener(() => onSelect(location));
        placeholderText.text = location.displayName;
        if (place.colorSprite != null)
        {
            placeholderText.gameObject.SetActive(false);
            picture.sprite = place.colorSprite;
            picture.SetNativeSize();
            ((RectTransform)transform).sizeDelta = picture.rectTransform.sizeDelta;
        }
        Refresh();
    }

    // 장소 화면에서 지도로 돌아오면 다시 켜지므로 그때마다 조사 상태를 확인한다.
    void OnEnable()
    {
        if (Location != null) Refresh();
    }

    void Refresh()
    {
        bool done = Location.props.Count > 0
            && Location.props.TrueForAll(prop => GameState.Instance.CollectedCards.Contains(prop.card));
        button.interactable = !done;
        stamp.SetActive(done);
        if (place.colorSprite != null)
        {
            picture.sprite = done && place.graySprite != null ? place.graySprite : place.colorSprite;
            picture.color = done && place.graySprite == null ? emptyDoneColor : Color.white;
        }
        else picture.color = done ? emptyDoneColor : Color.white;
        ShowHover(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ShowHover(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ShowHover(false);
    }

    void ShowHover(bool on)
    {
        nameTag.SetActive(button.interactable);
        picture.rectTransform.anchoredPosition = on && button.interactable ? Vector2.up * hoverLift : Vector2.zero;
        if (on) transform.SetAsLastSibling(); // 이름표가 옆 건물에 가리지 않게 한다.
    }
}
