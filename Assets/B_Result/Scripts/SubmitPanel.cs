using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 모은 카드 중 슬롯에 넣은 것을 무당에게 제출한다.
public class SubmitPanel : MonoBehaviour
{
    public DraggableCard cardPrefab;
    public Sprite[] previews = System.Array.Empty<Sprite>();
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

    static readonly Color HoverFrameColor = new Color32(255, 246, 230, 255);
    static readonly Color HoverBgColor = new Color32(40, 36, 52, 248);
    static readonly Color HoverTitleColor = new Color32(255, 211, 122, 255);
    static readonly Color HoverBodyColor = new Color32(255, 246, 230, 255);

    RectTransform hoverBox;
    TMP_Text hoverTitle;
    TMP_Text hoverBody;
    DraggableCard hoveredCard;
    DraggableCard detailCard;
    readonly Vector3[] cardCorners = new Vector3[4];

    void Start()
    {
        detailRoot.SetActive(false);
        confirmRoot.SetActive(false);
        SetupDetailClose();
        BuildHoverBox();
        submitButton.onClick.AddListener(OnSubmitClicked);
        confirmYes.onClick.AddListener(() => GameFlow.GoTo(Phase.Verdict));
        confirmNo.onClick.AddListener(() => confirmRoot.SetActive(false));

        if (GameState.Instance == null) return;
        foreach (SceneCardData data in GameState.Instance.CollectedCards)
        {
            DraggableCard card = Instantiate(cardPrefab, cardList);
            var picture = data.image != null ? data.image : System.Array.Find(previews, s => s != null && s.name == data.id);
            card.Bind(data, picture);
            card.Clicked += ShowDetail;
            card.RightClicked += ToggleSlot;
            card.Hovered += ShowHover;
            card.Unhovered += HideHover;
        }
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null || !keys.escapeKey.wasPressedThisFrame) return;
        if (confirmRoot != null && confirmRoot.activeSelf) confirmRoot.SetActive(false);
        else if (detailRoot != null && detailRoot.activeSelf) CloseDetail();
    }

    void OnDisable()
    {
        hoveredCard = null;
        detailCard = null;
        if (hoverBox != null) hoverBox.gameObject.SetActive(false);
    }

    void SetupDetailClose()
    {
        if (detailRoot == null) return;
        if (detailRoot.TryGetComponent(out Image bg)) bg.raycastTarget = true;
        var closeBtn = detailRoot.GetComponent<Button>();
        if (closeBtn == null)
        {
            closeBtn = detailRoot.AddComponent<Button>();
            closeBtn.transition = Selectable.Transition.None;
        }
        closeBtn.onClick.AddListener(CloseDetail);

        var hintGo = new GameObject("CloseHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        var hintRect = (RectTransform)hintGo.transform;
        hintRect.SetParent(detailRoot.transform, false);
        hintRect.anchorMin = new Vector2(0f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.offsetMin = new Vector2(8f, 6f);
        hintRect.offsetMax = new Vector2(-8f, 22f);
        var hint = hintGo.GetComponent<TextMeshProUGUI>();
        if (detailTitle != null && detailTitle.font != null) hint.font = detailTitle.font;
        hint.fontSize = 12;
        hint.color = new Color32(184, 169, 201, 255);
        hint.alignment = TextAlignmentOptions.Center;
        hint.raycastTarget = false;
        hint.text = "[ESC / 클릭] 닫기";
    }

    void CloseDetail()
    {
        detailCard = null;
        if (detailRoot != null) detailRoot.SetActive(false);
    }

    void ToggleSlot(DraggableCard card)
    {
        if (card == null) return;
        HideHover(card);
        if (card.InSlot)
        {
            card.ReturnHome();
            return;
        }
        foreach (CardSlot slot in slots)
        {
            if (slot != null && slot.Card == null)
            {
                slot.Assign(card);
                return;
            }
        }
    }

    void BuildHoverBox()
    {
        var boxGo = new GameObject("HoverPreview", typeof(RectTransform), typeof(Image), typeof(CanvasGroup),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        hoverBox = (RectTransform)boxGo.transform;
        hoverBox.SetParent(transform, false);
        hoverBox.anchorMin = hoverBox.anchorMax = new Vector2(0.5f, 0.5f);
        hoverBox.pivot = new Vector2(0.5f, 0f);
        hoverBox.sizeDelta = new Vector2(196f, 0f);
        if (confirmRoot != null) hoverBox.SetSiblingIndex(confirmRoot.transform.GetSiblingIndex());

        var canvasGroup = boxGo.GetComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        Sprite rounded = detailRoot != null && detailRoot.TryGetComponent(out Image detailBg) ? detailBg.sprite : null;
        var frameImg = boxGo.GetComponent<Image>();
        frameImg.sprite = rounded;
        frameImg.type = rounded != null ? Image.Type.Sliced : Image.Type.Simple;
        frameImg.color = HoverFrameColor;
        frameImg.raycastTarget = false;

        var outerLayout = boxGo.GetComponent<VerticalLayoutGroup>();
        outerLayout.padding = new RectOffset(2, 2, 2, 2);
        outerLayout.childControlWidth = outerLayout.childControlHeight = true;
        outerLayout.childForceExpandWidth = true;
        outerLayout.childForceExpandHeight = false;

        var outerFitter = boxGo.GetComponent<ContentSizeFitter>();
        outerFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        outerFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        var innerRect = (RectTransform)innerGo.transform;
        innerRect.SetParent(hoverBox, false);
        innerRect.sizeDelta = new Vector2(192f, 0f);
        var innerImg = innerGo.GetComponent<Image>();
        innerImg.sprite = rounded;
        innerImg.type = rounded != null ? Image.Type.Sliced : Image.Type.Simple;
        innerImg.color = HoverBgColor;
        innerImg.raycastTarget = false;

        var innerLayout = innerGo.GetComponent<VerticalLayoutGroup>();
        innerLayout.padding = new RectOffset(8, 8, 6, 6);
        innerLayout.spacing = 3f;
        innerLayout.childControlWidth = innerLayout.childControlHeight = true;
        innerLayout.childForceExpandWidth = true;
        innerLayout.childForceExpandHeight = false;

        TMP_FontAsset font = detailTitle != null ? detailTitle.font : null;
        hoverTitle = CreateHoverText("Title", innerRect, font, HoverTitleColor);
        hoverBody = CreateHoverText("Body", innerRect, font, HoverBodyColor);
        hoverBox.gameObject.SetActive(false);
    }

    static TMP_Text CreateHoverText(string name, Transform parent, TMP_FontAsset font, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(176f, 0f);
        var text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = 12;
        text.color = color;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    void ShowHover(DraggableCard card)
    {
        if (card == null || card.Data == null || hoverBox == null) return;
        if (confirmRoot != null && confirmRoot.activeSelf) return;
        hoveredCard = card;
        hoverTitle.text = card.Data.title;
        hoverBody.text = card.Data.description;
        hoverBox.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(hoverBox);
        PositionHoverBox((RectTransform)card.transform);
    }

    void HideHover(DraggableCard card)
    {
        if (hoveredCard != card) return;
        hoveredCard = null;
        if (hoverBox != null) hoverBox.gameObject.SetActive(false);
    }

    void PositionHoverBox(RectTransform cardRect)
    {
        var panelRect = (RectTransform)transform;
        cardRect.GetWorldCorners(cardCorners);
        Vector3 bl = panelRect.InverseTransformPoint(cardCorners[0]);
        Vector3 tr = panelRect.InverseTransformPoint(cardCorners[2]);

        float w = hoverBox.rect.width;
        float h = hoverBox.rect.height;
        Rect bounds = panelRect.rect;
        float minX = bounds.xMin + 8f + w * 0.5f;
        float maxX = bounds.xMax - 8f - w * 0.5f;
        float minY = bounds.yMin + 8f;
        float maxY = bounds.yMax - 26f; // 위쪽 HUD(22px) 아래 여백

        float x = Mathf.Clamp((bl.x + tr.x) * 0.5f, minX, maxX);
        float y = tr.y + 6f;
        if (y + h > maxY) y = bl.y - 6f - h;
        y = Mathf.Clamp(y, minY, Mathf.Max(minY, maxY - h));
        hoverBox.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
    }

    void ShowDetail(DraggableCard card)
    {
        if (detailRoot.activeSelf && detailCard == card)
        {
            CloseDetail();
            return;
        }
        detailCard = card;
        SceneCardData data = card.Data;
        detailTitle.text = data.title;
        detailDescription.text = data.description;
        detailImage.sprite = card.image.sprite;
        detailImage.color = detailImage.sprite != null ? Color.white : emptyImageColor;
        if (detailImage.sprite != null) detailImage.SetNativeSize();
        detailRoot.SetActive(true);
    }

    void OnSubmitClicked()
    {
        HideHover(hoveredCard);
        Submitted.Clear();
        foreach (CardSlot slot in slots)
            if (slot.Card != null) Submitted.Add(slot.Card.Data);

        if (Submitted.Count == 0) confirmRoot.SetActive(true);
        else GameFlow.GoTo(Phase.Verdict);
    }
}
