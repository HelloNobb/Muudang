using TMPro;
using UnityEngine;

// 위치는 배경 속 물건의 중심이다. 문은 항상, 소품은 유령이 접근할 때만 표시한다.
public class PropMarker : MonoBehaviour
{
    public TMP_Text star;
    public LocationView.Clue Clue { get; private set; }
    public PropData Prop { get; private set; }
    public Vector2 Position => Clue.position;

    public void Setup(LocationView.Clue clue, PropData prop)
    {
        Clue = clue;
        Prop = prop;
        ((RectTransform)transform).anchoredPosition = Position;
        var plate = (RectTransform)star.transform.parent;
        if (clue.door)
        {
            plate.sizeDelta = new Vector2(56, 20);
            plate.anchoredPosition = Vector2.down * 38;
        }
        else
            plate.anchoredPosition = new Vector2(Position.x > 255 ? -28 : 28, Position.y > 110 ? -18 : 18);
    }

    public void Refresh(bool nearby, bool inSight, bool seen)
    {
        star.transform.parent.gameObject.SetActive(Clue.door || inSight);
        if (Clue.door) star.text = nearby ? $"E {Clue.label}" : Clue.label;
        else star.text = nearby ? "E" : seen ? "·" : "?";
        star.color = nearby ? new Color32(255, 226, 161, 255) : Color.white;
    }
}
