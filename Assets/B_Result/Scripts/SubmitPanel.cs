using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 모은 카드 중 슬롯에 넣은 것을 무당에게 제출한다.
public class SubmitPanel : MonoBehaviour
{
    public DraggableCard cardPrefab;
    public Transform cardList;
    public CardSlot[] slots;
    public Button submitButton;

    [Header("상세 보기")]
    public GameObject detailRoot;
    public Image detailImage;
    public TMP_Text detailTitle;
    public TMP_Text detailDescription;
    public Color emptyImageColor = Color.gray; // 그림이 없는 카드에 쓰는 단색

    [Header("0장 제출 확인")]
    public GameObject confirmRoot;
    public Button confirmYes;
    public Button confirmNo;

    // 제출한 카드. VerdictPanel이 읽는다.
    public List<SceneCardData> Submitted { get; } = new List<SceneCardData>();

    void Start()
    {
        detailRoot.SetActive(false);
        confirmRoot.SetActive(false);
        submitButton.onClick.AddListener(OnSubmitClicked);
        confirmYes.onClick.AddListener(() => GameFlow.GoTo(Phase.Verdict));
        confirmNo.onClick.AddListener(() => confirmRoot.SetActive(false));

        if (GameState.Instance == null) return;
        foreach (SceneCardData data in GameState.Instance.CollectedCards)
        {
            DraggableCard card = Instantiate(cardPrefab, cardList);
            card.Bind(data);
            card.Clicked += ShowDetail;
        }
    }

    void ShowDetail(DraggableCard card)
    {
        SceneCardData data = card.Data;
        detailTitle.text = data.title;
        detailDescription.text = data.description;
        detailImage.sprite = data.image;
        detailImage.color = data.image != null ? Color.white : emptyImageColor;
        if (data.image != null) detailImage.SetNativeSize();
        detailRoot.SetActive(true);
    }

    void OnSubmitClicked()
    {
        Submitted.Clear();
        foreach (CardSlot slot in slots)
            if (slot.Card != null) Submitted.Add(slot.Card.Data);

        if (Submitted.Count == 0) confirmRoot.SetActive(true);
        else GameFlow.GoTo(Phase.Verdict);
    }
}
