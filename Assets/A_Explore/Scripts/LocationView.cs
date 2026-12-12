using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 장소 화면: 배경과 소품 버튼을 배치하고, 소품 조회(영적능력 차감, 카드 획득, 카드 팝업)를 처리한다.
public class LocationView : MonoBehaviour
{
    [SerializeField] Image background;
    [SerializeField] TMP_Text titleText;
    [SerializeField] RectTransform propArea;
    [SerializeField] PropButton propButtonPrefab;
    [SerializeField] Color placeholderColor = new Color(0.45f, 0.42f, 0.52f);
    [SerializeField] TMP_Text tooltipText;
    [SerializeField] TMP_Text feedbackText;
    [SerializeField] float feedbackSeconds = 1.5f;

    [Header("장면 카드 팝업")]
    [SerializeField] GameObject cardPopup;
    [SerializeField] Image cardImage;
    [SerializeField] TMP_Text cardTitle;
    [SerializeField] TMP_Text cardDescription;
    [SerializeField] Button cardCloseButton;

    readonly List<PropButton> propButtons = new List<PropButton>();

    // 팝업 닫기 버튼을 연결한다.
    void Awake()
    {
        cardCloseButton.onClick.AddListener(() => cardPopup.SetActive(false));
    }

    // 장소 화면을 켜고, 이전 소품 버튼을 지운 뒤 이 장소의 소품을 배치한다.
    public void Show(LocationData location)
    {
        gameObject.SetActive(true);
        titleText.text = location.displayName;
        SetSprite(background, location.background);

        foreach (var propButton in propButtons) Destroy(propButton.gameObject);
        propButtons.Clear();
        foreach (var prop in location.props)
        {
            var propButton = Instantiate(propButtonPrefab, propArea);
            var rect = (RectTransform)propButton.transform;
            rect.anchorMin = rect.anchorMax = prop.position;
            propButton.Setup(prop, this);
            propButtons.Add(propButton);
        }

        cardPopup.SetActive(false);
        HideTooltip();
        HideFeedback();
        RefreshButtons();
    }

    // 영적능력을 써서 소품을 조회한다. 성공하면 카드를 얻고 팝업을 띄우고, 실패하면 부족 피드백을 띄운다.
    public void Inspect(PropButton propButton)
    {
        var state = GameState.Instance;
        if (!state.TrySpendSpirit(propButton.Prop.spiritCost))
        {
            feedbackText.text = "영적능력이 부족하다";
            CancelInvoke(nameof(HideFeedback));
            Invoke(nameof(HideFeedback), feedbackSeconds);
            return;
        }

        state.AddCard(propButton.Prop.card);
        ShowCard(propButton.Prop.card);
        RefreshButtons();
    }

    // 소품 이름과 조회 비용을 보여 준다. 잠긴 소품이면 먼저 볼 소품도 알려 준다.
    public void ShowTooltip(PropData prop)
    {
        tooltipText.text = IsLocked(prop)
            ? $"{prop.displayName}  ({prop.unlockAfter.displayName}부터 조회)"
            : $"{prop.displayName}  영적능력 {prop.spiritCost}";
    }

    // 소품 설명을 지운다.
    public void HideTooltip()
    {
        tooltipText.text = "";
    }

    // 부족 피드백을 지운다.
    void HideFeedback()
    {
        feedbackText.text = "";
    }

    // 모은 카드를 기준으로 모든 소품 버튼의 조회함·잠금 상태를 갱신한다.
    void RefreshButtons()
    {
        var collected = GameState.Instance.CollectedCards;
        foreach (var propButton in propButtons)
            propButton.Refresh(collected.Contains(propButton.Prop.card), IsLocked(propButton.Prop));
    }

    // unlockAfter 소품을 아직 조회하지 않았으면 잠김이다.
    bool IsLocked(PropData prop)
    {
        return prop.unlockAfter != null && !GameState.Instance.CollectedCards.Contains(prop.unlockAfter.card);
    }

    // 장면 카드 팝업에 제목, 설명, 그림을 채워 띄운다.
    void ShowCard(SceneCardData card)
    {
        cardTitle.text = card.title;
        cardDescription.text = card.description;
        SetSprite(cardImage, card.image);
        cardPopup.SetActive(true);
    }

    // 그림이 있으면 그대로, 없으면 단색 자리표시로 보여 준다.
    void SetSprite(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.color = sprite != null ? Color.white : placeholderColor;
    }
}
