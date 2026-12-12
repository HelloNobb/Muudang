using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 장소 화면의 소품 버튼 하나. 클릭과 마우스 올림을 LocationView에 전달한다.
public class PropButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] Button button;
    [SerializeField] TMP_Text label;

    public PropData Prop { get; private set; }
    LocationView owner;

    // 소품 데이터와 주인 화면을 연결하고 클릭 리스너를 단다.
    public void Setup(PropData prop, LocationView view)
    {
        Prop = prop;
        owner = view;
        button.onClick.AddListener(() => owner.Inspect(this));
    }

    // 조회함·잠금 상태에 맞게 글자와 클릭 가능 여부를 바꾼다.
    public void Refresh(bool viewed, bool locked)
    {
        button.interactable = !viewed && !locked;
        if (viewed) label.text = $"{Prop.displayName}\n(조회함)";
        else if (locked) label.text = $"{Prop.displayName}\n(잠김)";
        else label.text = Prop.displayName;
    }

    // 마우스를 올리면 이름과 비용을 보여 준다.
    public void OnPointerEnter(PointerEventData eventData)
    {
        owner.ShowTooltip(Prop);
    }

    // 마우스가 나가면 설명을 지운다.
    public void OnPointerExit(PointerEventData eventData)
    {
        owner.HideTooltip();
    }
}
