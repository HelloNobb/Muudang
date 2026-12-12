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

    static readonly Color HoverBgColor = new Color32(40, 36, 52, 248);
    static readonly Color HoverTitleColor = new Color32(255, 211, 122, 255);
    static readonly Color HoverBodyColor = new Color32(255, 246, 230, 255);

    RectTransform hoverBox;
    CanvasGroup hoverGroup;
    Vector2 hoverTargetPos;
    float hoverAnimT = 1f;
    CanvasGroup detailGroup;
    RectTransform detailRect;
    Vector2 detailBasePos;
    float detailAnimT = 1f;
    TMP_Text hoverTitle;
    TMP_Text hoverBody;
    DraggableCard hoveredCard;
    DraggableCard detailCard;
    readonly Vector3[] cardCorners = new Vector3[4];

    void Start()
    {
        if (detailRoot != null)
        {
            detailRect = (RectTransform)detailRoot.transform;
            detailBasePos = detailRect.anchoredPosition;
            detailGroup = detailRoot.GetComponent<CanvasGroup>();
            if (detailGroup == null) detailGroup = detailRoot.AddComponent<CanvasGroup>();
        }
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
        float dt = Time.deltaTime;
        if (hoverBox != null && hoverBox.gameObject.activeSelf && hoverAnimT < 1f)
        {
            hoverAnimT = Mathf.Min(1f, hoverAnimT + dt / 0.11f);
            float eased = 1f - (1f - hoverAnimT) * (1f - hoverAnimT);
            if (hoverGroup != null) hoverGroup.alpha = eased;
            hoverBox.anchoredPosition = hoverTargetPos + new Vector2(0f, Mathf.Round((1f - eased) * -5f));
        }
        if (detailRoot != null && detailRoot.activeSelf && detailAnimT < 1f)
        {
            detailAnimT = Mathf.Min(1f, detailAnimT + dt / 0.12f);
            float eased = 1f - (1f - detailAnimT) * (1f - detailAnimT);
            if (detailGroup != null) detailGroup.alpha = eased;
            if (detailRect != null) detailRect.anchoredPosition = detailBasePos + new Vector2(0f, Mathf.Round((1f - eased) * -6f));
        }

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
        hoverBox.sizeDelta = new Vector2(204f, 0f);
        if (confirmRoot != null) hoverBox.SetSiblingIndex(confirmRoot.transform.GetSiblingIndex());

        hoverGroup = boxGo.GetComponent<CanvasGroup>();
        hoverGroup.blocksRaycasts = false;
        hoverGroup.interactable = false;

        Sprite panelSprite = detailRoot != null && detailRoot.TryGetComponent(out Image detailBg) ? detailBg.sprite : null;
        var bgImg = boxGo.GetComponent<Image>();
        bgImg.sprite = panelSprite;
        bgImg.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        bgImg.color = panelSprite != null ? Color.white : HoverBgColor;
        bgImg.raycastTarget = false;

        var layout = boxGo.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 9, 9);
        layout.spacing = 4f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = boxGo.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_FontAsset font = detailTitle != null ? detailTitle.font : null;
        hoverTitle = CreateHoverText("Title", hoverBox, font, HoverTitleColor);
        hoverBody = CreateHoverText("Body", hoverBox, font, HoverBodyColor);
        hoverBox.gameObject.SetActive(false);
    }

    static TMP_Text CreateHoverText(string name, Transform parent, TMP_FontAsset font, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(180f, 0f);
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
        hoverTargetPos = new Vector2(Mathf.Round(x), Mathf.Round(y));
        hoverAnimT = 0f;
        if (hoverGroup != null) hoverGroup.alpha = 0f;
        hoverBox.anchoredPosition = hoverTargetPos + new Vector2(0f, -5f);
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
        detailAnimT = 0f;
        if (detailGroup != null) detailGroup.alpha = 0f;
        if (detailRect != null) detailRect.anchoredPosition = detailBasePos + new Vector2(0f, -6f);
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
