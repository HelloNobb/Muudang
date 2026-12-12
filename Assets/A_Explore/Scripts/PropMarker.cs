using TMPro;
using UnityEngine;

// 배경 속 물건 중심에 놓는 조사 지점. 별은 유령에 가리지 않게 옆에 띄운다.
public class PropMarker : MonoBehaviour
{
    public TMP_Text star;
    public PropData Prop { get; private set; }
    public Sprite Preview { get; private set; }
    public Vector2 Position => ((RectTransform)transform).anchoredPosition;

    public void Setup(PropData prop, Sprite preview, Vector2 position)
    {
        Prop = prop;
        Preview = preview;
        ((RectTransform)transform).anchoredPosition = position;
        ((RectTransform)star.transform.parent).anchoredPosition = new Vector2(position.x > 255 ? -28 : 28, position.y > 110 ? -16 : 16);
    }

    public void Refresh(bool near)
    {
        bool viewed = GameState.Instance.CollectedCards.Contains(Prop.card);
        star.text = viewed ? "☆" : near ? "E" : "★";
        star.color = viewed ? new Color32(214, 202, 216, 255) : new Color32(255, 226, 161, 255);
    }
}
