using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 지도 위 장소 카드. 마우스를 올리면 떠오르고, 다 조사하면 흑백에 "조사 완료" 도장이 찍힌다.
public class MapBuilding : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Button button; // 움직이지 않는 클릭 영역. 그림이 떠올라도 마우스가 벗어나지 않는다.
    public RectTransform shadow; // 건물 발밑에 고정되는 그림자(호버 시 건물만 떠오른다)
    public Image picture; // 그림이 없으면 흰 네모에 장소 이름을 크게 쓴다.
    public TMP_Text placeholderText;
    public GameObject nameTag;
    public TMP_Text nameText;
    public GameObject stamp;
    public Color emptyDoneColor = Color.gray; // 그림이 없는 장소를 다 조사했을 때의 흑백
    public float hoverLift = 5f;

    public LocationData Location { get; private set; }

    static readonly Color TagCream = Color.white;
    static readonly Color TagHover = new Color32(255, 226, 161, 255);

    MapView.Place place;
    Image nameTagImage;
    Image shadowImage;
    Vector2 basePicturePos;
    bool hovered;
    float hoverT;

    public void Setup(LocationData location, MapView.Place mapPlace, Action<LocationData> onSelect)
    {
        Location = location;
        place = mapPlace;
        nameTagImage = nameTag != null ? nameTag.GetComponent<Image>() : null;
        shadowImage = shadow != null ? shadow.GetComponent<Image>() : null;
        nameText.text = location.displayName;
        button.onClick.AddListener(() => onSelect(location));
        placeholderText.text = location.displayName;
        var outline = picture.GetComponent<Outline>();
        if (place.colorSprite != null)
        {
            placeholderText.gameObject.SetActive(false);
            // UI Outline은 픽셀아트 스프라이트를 대각선 4회 중복 복제해 경계를 흐리게 하므로 끈다.
            if (outline != null) outline.enabled = false;
            picture.sprite = place.colorSprite;
            picture.SetNativeSize();
            var size = picture.rectTransform.sizeDelta;
            ((RectTransform)transform).sizeDelta = size;
            // 홀수 폭 스프라이트(pivot.x = 0.5)가 반픽셀 걸리지 않게 정수 픽셀에 맞춘다.
            basePicturePos = new Vector2(Mathf.RoundToInt(size.x) % 2 == 1 ? 0.5f : 0f, 0f);
            picture.rectTransform.anchoredPosition = basePicturePos;
            if (shadow != null)
            {
                shadow.sizeDelta = new Vector2(Mathf.Round(size.x * 0.88f), 11f);
                shadow.anchoredPosition = new Vector2(0f, location.id == "car" ? 6f : 3f);
            }
        }
        else
        {
            if (outline != null) outline.enabled = true;
            basePicturePos = Vector2.zero;
        }
        Refresh();
    }

    // 장소 화면에서 지도로 돌아오면 다시 켜지므로 그때마다 조사 상태를 확인한다.
    void OnEnable()
    {
        hoverT = 0f;
        hovered = false;
        if (Location != null) Refresh();
    }

    void Update()
    {
        float target = hovered && button.interactable ? 1f : 0f;
        if (Mathf.Approximately(hoverT, target)) return;
        hoverT = Mathf.MoveTowards(hoverT, target, Time.deltaTime * 8.5f);
        float eased = 1f - (1f - hoverT) * (1f - hoverT); // Smooth ease-out
        picture.rectTransform.anchoredPosition = basePicturePos + Vector2.up * Mathf.Round(eased * hoverLift);
        if (shadow != null)
        {
            float sx = Mathf.Lerp(1f, 0.86f, eased);
            shadow.localScale = new Vector3(sx, Mathf.Lerp(1f, 0.85f, eased), 1f);
        }
        if (shadowImage != null)
        {
            var c = shadowImage.color;
            c.a = Mathf.Lerp(0.38f, 0.24f, eased);
            shadowImage.color = c;
        }
    }

    void Refresh()
    {
        int collected = 0;
        var cards = GameState.Instance != null ? GameState.Instance.CollectedCards : null;
        if (cards != null)
            foreach (var prop in Location.props)
                if (prop != null && cards.Contains(prop.card)) collected++;
        bool done = Location.props.Count > 0 && collected >= Location.props.Count;
        button.interactable = !done;
        stamp.SetActive(done);
        nameText.text = !done && collected > 0 ? $"{Location.displayName} ({collected}장)" : Location.displayName;
        if (place.colorSprite != null)
        {
            picture.sprite = done && place.graySprite != null ? place.graySprite : place.colorSprite;
            picture.color = done && place.graySprite == null ? emptyDoneColor : Color.white;
        }
        else picture.color = done ? emptyDoneColor : Color.white;
        hovered = false;
        hoverT = 0f;
        picture.rectTransform.anchoredPosition = basePicturePos;
        if (shadow != null) shadow.localScale = Vector3.one;
        if (shadowImage != null) shadowImage.color = new Color(1f, 1f, 1f, 0.38f);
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
        hovered = on && button.interactable;
        nameTag.SetActive(button.interactable);
        if (nameTagImage != null) nameTagImage.color = hovered ? TagHover : TagCream;
        if (hovered) transform.SetAsLastSibling(); // 이름표가 옆 건물에 가리지 않게 한다.
    }
}
