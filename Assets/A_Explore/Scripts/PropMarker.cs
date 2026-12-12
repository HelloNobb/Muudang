using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 위치는 배경 속 물건의 중심이다. 문은 항상, 소품은 유령이 접근할 때만 표시한다.
public class PropMarker : MonoBehaviour
{
    static readonly Color Highlight = new Color32(255, 226, 161, 255);
    static readonly Color Cream = new Color32(255, 246, 230, 255);
    static readonly Color Muted = new Color32(184, 169, 201, 255);
    static readonly Color PlateIdle = new Color32(226, 220, 238, 240);
    static readonly Color PlateNear = Color.white;

    public TMP_Text star;
    public LocationView.Clue Clue { get; private set; }
    public PropData Prop { get; private set; }
    public Vector2 Position => Clue.position;

    Image plateImage;

    public void Setup(LocationView.Clue clue, PropData prop)
    {
        Clue = clue;
        Prop = prop;
        ((RectTransform)transform).anchoredPosition = Position;
        var plate = (RectTransform)star.transform.parent;
        plateImage = plate.GetComponent<Image>();
        if (clue.door)
        {
            plate.sizeDelta = new Vector2(60, 20);
            plate.anchoredPosition = Vector2.down * 38;
        }
        else
            plate.anchoredPosition = new Vector2(Position.x > 255 ? -28 : 28, Position.y > 110 ? -18 : 18);
    }

    public void Refresh(bool nearby, bool inSight, bool seen, bool collected = false, bool hovered = false)
    {
        bool active = nearby || hovered;
        bool unreadMemory = seen && Prop != null && !collected;
        star.transform.parent.gameObject.SetActive(Clue.door || inSight || unreadMemory || hovered);
        if (plateImage != null) plateImage.color = active ? PlateNear : PlateIdle;
        if (Clue.door)
        {
            star.text = nearby ? $"E {Clue.label}" : Clue.label;
            star.color = active ? Highlight : Cream;
            return;
        }
        if (nearby)
        {
            star.text = "E";
            star.color = Highlight;
        }
        else if (hovered)
        {
            star.text = unreadMemory ? "★" : collected ? "●" : "?";
            star.color = Highlight;
        }
        else if (collected)
        {
            star.text = "●";
            star.color = Muted;
        }
        else if (unreadMemory)
        {
            star.text = "★";
            star.color = Highlight;
        }
        else if (seen)
        {
            star.text = "·";
            star.color = Muted;
        }
        else
        {
            star.text = "?";
            star.color = Cream;
        }
    }
}
