using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LocationView : MonoBehaviour
{
    [System.Serializable]
    public class Clue
    {
        public string id, label;
        public Vector2 position;
        public bool door;
        public string observation, requires, blocked, discountFrom;
        public Sprite preview;
        public string question, retry;
        public string[] options;
        public int answer; // 0은 닫기, 선택지는 1부터 시작
    }

    [System.Serializable]
    public class Room
    {
        public string exitLabel;
        public string title;
        public Sprite background;
        public Clue[] clues;
    }

    public Room[] rooms;
    [SerializeField] Image background;       // ExploreSmokeTest 호환용 루트 Image(스프라이트 동기화)
    [SerializeField] RectTransform world;    // 패럴랙스·미세 흔들림이 적용되는 2.5D 방 컨테이너
    [SerializeField] Image roomBackground;   // 실제 그려지는 방 배경
    [SerializeField] TMP_Text titleText;
    [SerializeField] RectTransform propArea;
    [SerializeField] PropMarker markerPrefab;
    [SerializeField] TMP_Text tooltipText;
    [SerializeField] TMP_Text exitText;
    [SerializeField] TMP_Text progressText;

    [Header("유령 탐색")]
    [SerializeField] RectTransform ghost;
    [SerializeField] RectTransform exit;
    [SerializeField] float speed = 185f;
    [SerializeField] float reach = 40f;
    [SerializeField] float senseRadius = 88f;
    [SerializeField] int linkDiscount = 10; // TODO(기획) 관련 흔적까지 확인한 기억의 비용 절감
    [SerializeField] Image ghostBody;
    [SerializeField] Sprite[] ghostFlyFrames; // 아래, 오른아래, 오른, 오른위, 위 순서로 방향마다 프레임을 이어 붙인다. 왼쪽은 좌우 반전
    [SerializeField] int ghostFramesPerDirection = 4;
    [SerializeField] float ghostFramesPerSecond = 8f;

    [Header("관찰과 기억")]
    [SerializeField] GameObject cardPopup;
    [SerializeField] Image cardImage;
    [SerializeField] TMP_Text cardTitle;
    [SerializeField] TMP_Text cardDescription;
    [SerializeField] TMP_Text actionText;

    [Header("연출 에셋")]
    [SerializeField] Sprite lanternGlowSprite;
    [SerializeField] Sprite godRaySprite;
    [SerializeField] Sprite clickRingSprite;
    [SerializeField] Sprite windowFrameSprite;
    [SerializeField] Sprite choiceNormalSprite;
    [SerializeField] Sprite choiceSelectedSprite;
    [SerializeField] Sprite plateDarkSprite;

    static readonly Color Cream = new Color32(255, 246, 230, 255);
    static readonly Color Highlight = new Color32(255, 226, 161, 255);
    static readonly Color Coral = new Color32(255, 158, 138, 255);
    static readonly Color Ink = new Color32(42, 27, 46, 255);

    readonly List<PropMarker> markers = new();
    readonly HashSet<string> seen = new();
    System.Action returnToMap;
    LocationData location;
    Room room;

    // 이동·클릭 이동
    Vector2 position;
    bool hasMoveTarget;
    Vector2 moveTarget;
    PropMarker pendingMarker;
    bool pendingExit;
    PropMarker nearby;
    PropMarker hoveredMarker;
    bool hoveredExit;
    bool atExit;

    // 팝업·선택지
    enum Popup { Close, Puzzle, Memory }
    Popup mode;
    int choice, cost;
    bool inMemoryCinema;

    // 연출 컴포넌트
    Canvas rootCanvas;
    Image roomFade;
    float fadeAlpha;
    Image spiritFlash;
    float flashAlpha;
    ExploreAmbience ambience;
    RectTransform ambienceRect;
    Image exitPlate;
    GameObject tooltipPlate;

    // 팝업 흔들림·부드러운 등장·선택 버튼
    RectTransform popupBox;
    CanvasGroup popupBoxGroup;
    Vector2 popupBoxBasePos;
    float popupOpenT;
    float shakeTime;
    int ghostDirection;
    bool ghostMoving;
    float ghostAnimationTime;
    float worldShakeTime;
    float worldShakeStrength;
    Vector2 panOffset;

    RectTransform choiceBar;
    Button[] choiceButtons;
    Image[] choiceButtonImages;
    TMP_Text[] choiceButtonLabels;
    GameObject actionPlate;

    // 시네마틱 기억 컷신
    GameObject memoryCinema;
    CanvasGroup memoryCinemaGroup;
    RectTransform letterboxTop;
    RectTransform letterboxBottom;
    Image cinemaImage;
    TMP_Text cinemaTitle;
    TMP_Text cinemaBody;
    float cinemaT;

    // 클릭 리플
    RectTransform clickRing;
    Image clickRingImage;
    float clickRingAge = 99f;

    public RectTransform GhostRect => ghost;
    public RectTransform ExitRect => exit;

    void EnsureVisuals()
    {
        if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;

        if (exitPlate == null && exit != null) exitPlate = exit.GetComponent<Image>();
        if (tooltipPlate == null && tooltipText != null && tooltipText.transform.parent != null)
            tooltipPlate = tooltipText.transform.parent.gameObject;

        Transform worldRoot = world != null ? (Transform)world : transform;
        if (world != null) world.localScale = Vector3.one;

        if (ambience == null)
        {
            int idx = propArea != null ? propArea.transform.GetSiblingIndex() : 0;
            ambience = ExploreAmbience.Attach(worldRoot, idx, lanternGlowSprite, godRaySprite);
            ambienceRect = (RectTransform)ambience.transform;
        }

        // 클릭 목적지 시안 리플
        if (clickRing == null)
        {
            var ringGo = new GameObject("ClickRing", typeof(RectTransform), typeof(Image));
            clickRing = (RectTransform)ringGo.transform;
            clickRing.SetParent(worldRoot, false);
            if (ghost != null) clickRing.SetSiblingIndex(ghost.GetSiblingIndex());
            clickRingImage = ringGo.GetComponent<Image>();
            clickRingImage.sprite = clickRingSprite;
            clickRingImage.raycastTarget = false;
            clickRing.sizeDelta = new Vector2(32f, 16f);
            ringGo.SetActive(false);
        }

        // 방 전환 어두운 페이드
        if (roomFade == null)
        {
            var go = new GameObject("RoomFade", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            roomFade = go.GetComponent<Image>();
            roomFade.color = Color.clear;
            roomFade.raycastTarget = false;
            if (cardPopup != null) rect.SetSiblingIndex(cardPopup.transform.GetSiblingIndex());
        }

        // 기억 해금 시안 영기 플래시
        if (spiritFlash == null)
        {
            var go = new GameObject("SpiritFlash", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            spiritFlash = go.GetComponent<Image>();
            spiritFlash.color = Color.clear;
            spiritFlash.raycastTarget = false;
            rect.SetAsLastSibling();
        }

        // 팝업 박스·클릭 선택 버튼·시네마틱 기억 뷰 구성
        if (popupBox == null && cardPopup != null)
        {
            popupBox = cardPopup.transform.Find("Box") as RectTransform;
            if (popupBox != null)
            {
                popupBoxBasePos = popupBox.anchoredPosition;
                popupBoxGroup = popupBox.GetComponent<CanvasGroup>();
                if (popupBoxGroup == null) popupBoxGroup = popupBox.gameObject.AddComponent<CanvasGroup>();
            }
            if (actionText != null && actionText.transform.parent != null)
                actionPlate = actionText.transform.parent.gameObject;

            // 팝업 배경 클릭으로 닫기 (Close 모드일 때)
            var backdropBtn = cardPopup.GetComponent<Button>();
            if (backdropBtn == null)
            {
                if (cardPopup.TryGetComponent(out Image bgImg)) bgImg.raycastTarget = true;
                backdropBtn = cardPopup.AddComponent<Button>();
                backdropBtn.transition = Selectable.Transition.None;
                backdropBtn.onClick.AddListener(OnBackdropClicked);
            }

            BuildChoiceButtons();
            BuildMemoryCinema();
        }
    }

    void BuildChoiceButtons()
    {
        if (popupBox == null || choiceBar != null) return;
        var barGo = new GameObject("ChoiceBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        choiceBar = (RectTransform)barGo.transform;
        choiceBar.SetParent(popupBox, false);
        choiceBar.anchorMin = new Vector2(0f, 0f);
        choiceBar.anchorMax = new Vector2(1f, 0f);
        choiceBar.offsetMin = new Vector2(14f, 12f);
        choiceBar.offsetMax = new Vector2(-14f, 38f);

        var layout = barGo.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        choiceButtons = new Button[4];
        choiceButtonImages = new Image[4];
        choiceButtonLabels = new TMP_Text[4];

        TMP_FontAsset font = actionText != null ? actionText.font : cardTitle.font;
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var btnGo = new GameObject($"Choice{i}", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)btnGo.transform;
            rect.SetParent(choiceBar, false);
            var img = btnGo.GetComponent<Image>();
            img.sprite = choiceNormalSprite;
            img.type = choiceNormalSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = btnGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => OnChoiceButtonClicked(idx));

            var trigger = btnGo.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => OnChoiceButtonHovered(idx));
            trigger.triggers.Add(enter);

            var lblGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var lblRect = (RectTransform)lblGo.transform;
            lblRect.SetParent(rect, false);
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = new Vector2(4f, 1f);
            lblRect.offsetMax = new Vector2(-4f, -1f);
            var lbl = lblGo.GetComponent<TextMeshProUGUI>();
            if (font != null) lbl.font = font;
            lbl.fontSize = 12;
            lbl.alignment = TextAlignmentOptions.Center;
            lbl.color = Cream;
            lbl.raycastTarget = false;

            choiceButtons[i] = btn;
            choiceButtonImages[i] = img;
            choiceButtonLabels[i] = lbl;
            btnGo.SetActive(false);
        }
    }

    void BuildMemoryCinema()
    {
        if (cardPopup == null || memoryCinema != null) return;
        TMP_FontAsset font = cardTitle != null ? cardTitle.font : null;

        memoryCinema = new GameObject("MemoryCinema", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(Button));
        var root = (RectTransform)memoryCinema.transform;
        root.SetParent(cardPopup.transform, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var dim = memoryCinema.GetComponent<Image>();
        dim.color = new Color(0.06f, 0.04f, 0.11f, 0.90f);
        dim.raycastTarget = true;
        memoryCinemaGroup = memoryCinema.GetComponent<CanvasGroup>();

        var closeBtn = memoryCinema.GetComponent<Button>();
        closeBtn.transition = Selectable.Transition.None;
        closeBtn.onClick.AddListener(ClosePopup);

        // 위·아래 레터박스 바 (640×360 기준 24px 정수 높이)
        letterboxTop = CreateRect("LetterboxTop", root, new Color32(14, 10, 22, 255));
        letterboxTop.anchorMin = new Vector2(0f, 1f);
        letterboxTop.anchorMax = new Vector2(1f, 1f);
        letterboxTop.pivot = new Vector2(0.5f, 1f);
        letterboxTop.sizeDelta = new Vector2(0f, 24f);
        letterboxTop.anchoredPosition = Vector2.zero;

        letterboxBottom = CreateRect("LetterboxBottom", root, new Color32(14, 10, 22, 255));
        letterboxBottom.anchorMin = new Vector2(0f, 0f);
        letterboxBottom.anchorMax = new Vector2(1f, 0f);
        letterboxBottom.pivot = new Vector2(0.5f, 0f);
        letterboxBottom.sizeDelta = new Vector2(0f, 24f);
        letterboxBottom.anchoredPosition = Vector2.zero;

        // 원본 1× 정수 배율(160×120) 기억 일러스트 + 금테 액자 (자막과 겹치지 않는 상단 중앙 배치)
        var frameRect = CreateRect("CinemaFrame", root, Color.white);
        frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, 0.5f);
        frameRect.sizeDelta = new Vector2(166f, 126f);
        frameRect.anchoredPosition = new Vector2(0f, 32f);
        var frameImg = frameRect.GetComponent<Image>();
        if (windowFrameSprite != null)
        {
            frameImg.sprite = windowFrameSprite;
            frameImg.type = Image.Type.Sliced;
        }
        else frameImg.color = Highlight;

        var maskRect = CreateRect("CinemaMask", root, new Color(0.18f, 0.14f, 0.25f, 1f));
        maskRect.anchorMin = maskRect.anchorMax = new Vector2(0.5f, 0.5f);
        maskRect.sizeDelta = new Vector2(160f, 120f);
        maskRect.anchoredPosition = new Vector2(0f, 32f);
        maskRect.gameObject.AddComponent<RectMask2D>();

        var imgRect = CreateRect("CinemaImage", maskRect, Color.white);
        imgRect.anchorMin = imgRect.anchorMax = new Vector2(0.5f, 0.5f);
        imgRect.sizeDelta = new Vector2(160f, 120f);
        imgRect.anchoredPosition = Vector2.zero;
        cinemaImage = imgRect.GetComponent<Image>();

        // 영화 자막 스타일 하단 패널 (프레임 하단 y=-31 아래 31px 여백 확보: y=-142..-62)
        var subRect = CreateRect("Subtitle", root, new Color(1f, 1f, 1f, 0.94f));
        subRect.anchorMin = subRect.anchorMax = new Vector2(0.5f, 0f);
        subRect.pivot = new Vector2(0.5f, 0f);
        subRect.sizeDelta = new Vector2(460f, 80f);
        subRect.anchoredPosition = new Vector2(0f, 38f);
        var subImg = subRect.GetComponent<Image>();
        if (plateDarkSprite != null)
        {
            subImg.sprite = plateDarkSprite;
            subImg.type = Image.Type.Sliced;
        }
        else subImg.color = new Color(0.10f, 0.08f, 0.16f, 0.92f);

        cinemaTitle = CreateText("Title", subRect, font, 12, Highlight, TextAlignmentOptions.Left);
        cinemaTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        cinemaTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        cinemaTitle.rectTransform.offsetMin = new Vector2(16f, -22f);
        cinemaTitle.rectTransform.offsetMax = new Vector2(-120f, -6f);

        var hintText = CreateText("Hint", subRect, font, 12, new Color32(184, 169, 201, 255), TextAlignmentOptions.Right);
        hintText.text = "[클릭 / E / ESC] 닫기";
        hintText.rectTransform.anchorMin = new Vector2(0f, 1f);
        hintText.rectTransform.anchorMax = new Vector2(1f, 1f);
        hintText.rectTransform.offsetMin = new Vector2(200f, -22f);
        hintText.rectTransform.offsetMax = new Vector2(-14f, -6f);

        cinemaBody = CreateText("Body", subRect, font, 12, Cream, TextAlignmentOptions.TopLeft);
        cinemaBody.rectTransform.anchorMin = Vector2.zero;
        cinemaBody.rectTransform.anchorMax = Vector2.one;
        cinemaBody.rectTransform.offsetMin = new Vector2(16f, 6f);
        cinemaBody.rectTransform.offsetMax = new Vector2(-16f, -24f);

        memoryCinema.SetActive(false);
    }

    static RectTransform CreateRect(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rect;
    }

    static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        var txt = go.GetComponent<TextMeshProUGUI>();
        if (font != null) txt.font = font;
        txt.fontSize = size;
        txt.color = color;
        txt.alignment = align;
        txt.raycastTarget = false;
        return txt;
    }

    void OnBackdropClicked()
    {
        if (mode == Popup.Close || inMemoryCinema) ClosePopup();
    }

    void OnChoiceButtonHovered(int index)
    {
        if (!cardPopup.activeSelf || inMemoryCinema) return;
        if (choiceButtons == null || index < 0 || index >= choiceButtons.Length || !choiceButtons[index].gameObject.activeSelf) return;
        if (mode == Popup.Close) return;
        choice = index;
        ShowChoice();
    }

    void OnChoiceButtonClicked(int index)
    {
        if (!cardPopup.activeSelf || inMemoryCinema) return;
        choice = index;
        ConfirmChoice();
    }

    void ResetPopupFeedback()
    {
        shakeTime = 0f;
        if (popupBox != null) popupBox.anchoredPosition = popupBoxBasePos;
        cardDescription.color = Cream;
    }

    void ClosePopup()
    {
        ResetPopupFeedback();
        inMemoryCinema = false;
        if (memoryCinema != null) memoryCinema.SetActive(false);
        if (popupBoxGroup != null) popupBoxGroup.alpha = 1f;
        cardPopup.SetActive(false);
    }

    void TriggerErrorFeedback()
    {
        shakeTime = 0.16f;
        worldShakeTime = 0.14f;
        worldShakeStrength = 2.5f;
        cardDescription.color = Coral;
    }

    void OpenPopupCommon()
    {
        hasMoveTarget = false;
        pendingMarker = null;
        pendingExit = false;
        inMemoryCinema = false;
        if (memoryCinema != null) memoryCinema.SetActive(false);
        if (popupBoxGroup != null) popupBoxGroup.alpha = 0f;
        popupOpenT = 0f;
        ResetPopupFeedback();
        cardPopup.SetActive(true);
    }

    public void Show(LocationData selected, System.Action onExit)
    {
        gameObject.SetActive(true);
        location = selected;
        returnToMap = onExit;
        EnterRoom(location.id, new Vector2(0, -76));
    }

    void EnterRoom(string id, Vector2 spawn)
    {
        EnsureVisuals();
        room = System.Array.Find(rooms, r => r.background.name == id);
        bool main = id == location.id;
        titleText.text = room != null ? room.title : location.displayName;
        exitText.text = main || room == null ? "지도로 [E]" : room.exitLabel;
        var bgSprite = main && location.background != null ? location.background : room?.background;
        if (background != null) background.sprite = bgSprite;
        if (roomBackground != null) roomBackground.sprite = bgSprite;

        foreach (var old in markers) Destroy(old.gameObject);
        markers.Clear();

        if (room != null)
        {
            foreach (var clue in room.clues)
                AddMarker(clue, location.props.Find(prop => prop.id == clue.id));
        }
        if (main)
            foreach (var prop in location.props)
                if (!System.Array.Exists(rooms, r => System.Array.Exists(r.clues, c => c.id == prop.id)))
                    AddMarker(new Clue { id = prop.id, label = prop.displayName,
                        position = Vector2.Scale(prop.position - Vector2.one * 0.5f, propArea.rect.size) }, prop);

        ClosePopup();
        ambience?.SetMood(ExploreAmbience.MoodForRoom(id));
        fadeAlpha = 0.48f;
        roomFade.color = new Color(0.08f, 0.06f, 0.12f, fadeAlpha);

        position = spawn;
        hasMoveTarget = false;
        pendingMarker = null;
        pendingExit = false;
        hoveredMarker = null;
        hoveredExit = false;
        ghost.anchoredPosition = spawn;

        panOffset = TargetPanOffset();
        ApplyWorldTransform(Vector2.zero);

        if (clickRing != null) clickRing.gameObject.SetActive(false);

        RefreshTarget();
        RefreshProgress();
    }

    void AddMarker(Clue clue, PropData prop)
    {
        var marker = Instantiate(markerPrefab, propArea);
        marker.Setup(clue, prop);
        markers.Add(marker);
    }

    Vector2 ClampGhostPos(Vector2 p)
    {
        var limit = (propArea.rect.size - ghost.rect.size) * 0.5f;
        return new Vector2(
            Mathf.Clamp(p.x, -limit.x, limit.x),
            Mathf.Clamp(p.y, -limit.y + 26f, limit.y - 22f));
    }

    Vector2 TargetPanOffset() => new Vector2(
        Mathf.Clamp(-position.x * 0.025f, -6f, 6f),
        Mathf.Clamp(-position.y * 0.025f, -4f, 4f));

    void ApplyWorldTransform(Vector2 shakeDelta)
    {
        // 방 본체는 1× 정수 픽셀을 유지하고(미세 흔들림만 적용), 환경 레이어(빛줄기·먼지)만 패럴랙스 시차를 준다.
        if (world != null)
            world.anchoredPosition = new Vector2(Mathf.Round(shakeDelta.x), Mathf.Round(shakeDelta.y));
        if (ambienceRect != null)
            ambienceRect.anchoredPosition = new Vector2(Mathf.Round(panOffset.x), Mathf.Round(panOffset.y));
    }

    void SpawnClickRing(Vector2 pos)
    {
        if (clickRing == null) return;
        clickRing.anchoredPosition = new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y - 12f));
        clickRing.localScale = Vector3.one * 0.45f;
        clickRingImage.color = new Color(0.84f, 0.95f, 0.94f, 0.92f);
        clickRingAge = 0f;
        clickRing.gameObject.SetActive(true);
    }

    void UpdateEffects(float dt)
    {
        // 방 전환 페이드
        if (fadeAlpha > 0f && roomFade != null)
        {
            fadeAlpha = Mathf.Max(0f, fadeAlpha - dt * 3f);
            roomFade.color = new Color(0.08f, 0.06f, 0.12f, fadeAlpha);
        }

        // 기억 해금 영기 플래시
        if (flashAlpha > 0f && spiritFlash != null)
        {
            flashAlpha = Mathf.Max(0f, flashAlpha - dt * 1.4f);
            spiritFlash.color = new Color(0.84f, 0.96f, 0.95f, flashAlpha);
        }

        // 2.5D 카메라 팔로우 패럴랙스 + 미세 흔들림
        panOffset = Vector2.Lerp(panOffset, TargetPanOffset(), Mathf.Min(1f, dt * 5.5f));
        Vector2 worldShake = Vector2.zero;
        if (worldShakeTime > 0f)
        {
            worldShakeTime = Mathf.Max(0f, worldShakeTime - dt);
            worldShake = new Vector2(
                Mathf.Sin(worldShakeTime * 82f) * worldShakeStrength,
                Mathf.Cos(worldShakeTime * 68f) * worldShakeStrength * 0.6f);
        }
        ApplyWorldTransform(worldShake);

        // 팝업 부드러운 등장 + 오답 흔들림
        if (cardPopup != null && cardPopup.activeSelf)
        {
            if (inMemoryCinema && memoryCinema != null)
            {
                cinemaT = Mathf.Min(1f, cinemaT + dt / 0.18f);
                float eased = 1f - (1f - cinemaT) * (1f - cinemaT);
                if (memoryCinemaGroup != null) memoryCinemaGroup.alpha = eased;
                float barH = Mathf.Round(Mathf.Lerp(0f, 24f, eased));
                if (letterboxTop != null) letterboxTop.sizeDelta = new Vector2(0f, barH);
                if (letterboxBottom != null) letterboxBottom.sizeDelta = new Vector2(0f, barH);
            }
            else if (popupBox != null)
            {
                popupOpenT = Mathf.Min(1f, popupOpenT + dt / 0.12f);
                float eased = 1f - (1f - popupOpenT) * (1f - popupOpenT);
                if (popupBoxGroup != null) popupBoxGroup.alpha = eased;
                float slideY = Mathf.Round((1f - eased) * -6f);
                float shakeX = 0f;
                if (shakeTime > 0f)
                {
                    shakeTime = Mathf.Max(0f, shakeTime - dt);
                    shakeX = shakeTime > 0f ? Mathf.Round(Mathf.Sin(shakeTime * 75f) * 3f) : 0f;
                }
                popupBox.anchoredPosition = popupBoxBasePos + new Vector2(shakeX, slideY);
            }
        }

        // 클릭 리플 확산
        if (clickRing != null && clickRing.gameObject.activeSelf)
        {
            clickRingAge += dt;
            float t = clickRingAge / 0.28f;
            if (t >= 1f) clickRing.gameObject.SetActive(false);
            else
            {
                float eased = 1f - (1f - t) * (1f - t);
                clickRing.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.35f, eased);
                clickRingImage.color = new Color(0.84f, 0.95f, 0.94f, (1f - t) * 0.85f);
            }
        }
    }

    bool TryGetRoomMousePos(out Vector2 localPos)
    {
        localPos = default;
        var mouse = Mouse.current;
        if (mouse == null || propArea == null) return false;
        Camera cam = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(propArea, mouse.position.ReadValue(), cam, out localPos))
            return false;
        return Mathf.Abs(localPos.x) <= 320f && localPos.y >= -180f && localPos.y <= 156f;
    }

    PropMarker FindMarkerAt(Vector2 clickPos, float radius)
    {
        PropMarker bestMarker = null;
        float bestDist = radius;
        foreach (var m in markers)
        {
            float d = Vector2.Distance(clickPos, m.Position);
            if (m.star != null && m.star.transform.parent != null && m.star.transform.parent.gameObject.activeSelf)
            {
                var plate = (RectTransform)m.star.transform.parent;
                float dPlate = Vector2.Distance(clickPos, m.Position + plate.anchoredPosition);
                d = Mathf.Min(d, dPlate);
            }
            if (d < bestDist)
            {
                bestDist = d;
                bestMarker = m;
            }
        }
        return bestMarker;
    }

    bool IsPointOnExit(Vector2 p)
    {
        if (exit == null) return false;
        var e = exit.anchoredPosition;
        return Mathf.Abs(p.x - e.x) <= 52f && Mathf.Abs(p.y - e.y) <= 16f;
    }

    void UpdateHoverAndClick()
    {
        PropMarker prevHover = hoveredMarker;
        bool prevHoverExit = hoveredExit;
        hoveredMarker = null;
        hoveredExit = false;

        if (TryGetRoomMousePos(out Vector2 mousePos))
        {
            hoveredMarker = FindMarkerAt(mousePos, 36f);
            hoveredExit = hoveredMarker == null && IsPointOnExit(mousePos);

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                if (hoveredMarker != null)
                {
                    SpawnClickRing(hoveredMarker.Position);
                    if (Vector2.Distance(position, hoveredMarker.Position) <= reach)
                    {
                        nearby = hoveredMarker;
                        InteractWithMarker(hoveredMarker);
                        return;
                    }
                    hasMoveTarget = true;
                    moveTarget = ClampGhostPos(hoveredMarker.Position);
                    pendingMarker = hoveredMarker;
                    pendingExit = false;
                }
                else if (hoveredExit)
                {
                    SpawnClickRing(exit.anchoredPosition);
                    if (Vector2.Distance(position, exit.anchoredPosition) <= reach)
                    {
                        DoExit();
                        return;
                    }
                    hasMoveTarget = true;
                    moveTarget = ClampGhostPos(exit.anchoredPosition);
                    pendingMarker = null;
                    pendingExit = true;
                }
                else
                {
                    hasMoveTarget = true;
                    moveTarget = ClampGhostPos(mousePos);
                    pendingMarker = null;
                    pendingExit = false;
                    SpawnClickRing(moveTarget);
                }
            }
        }

        if (prevHover != hoveredMarker || prevHoverExit != hoveredExit)
            RefreshTarget();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        UpdateEffects(dt);
        AnimateGhost();
        ghostMoving = false;

        var keys = Keyboard.current;
        bool interact = keys != null && (keys.eKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame);

        if (cardPopup.activeSelf)
        {
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                ClosePopup();
                return;
            }
            if (!inMemoryCinema && mode != Popup.Close && keys != null)
            {
                int step = (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) ? 1
                    : (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) ? -1 : 0;
                if (step != 0)
                {
                    int last = mode == Popup.Puzzle ? nearby.Clue.options.Length : 1;
                    choice = Mathf.Clamp(choice + step, 0, last);
                    ShowChoice();
                }
            }
            if (interact) ConfirmChoice();
            return;
        }

        if (keys != null && keys.escapeKey.wasPressedThisFrame)
        {
            returnToMap?.Invoke();
            return;
        }

        // 마우스 호버 및 클릭 이동 처리
        UpdateHoverAndClick();
        if (cardPopup.activeSelf || !gameObject.activeSelf) return;

        // 키보드 입력(WASD/방향키) — 클릭 이동을 즉시 취소하고 수동 조작
        Vector2 keyDir = Vector2.zero;
        if (keys != null)
        {
            float moveX = Mathf.Max(keys.dKey.ReadValue(), keys.rightArrowKey.ReadValue())
                        - Mathf.Max(keys.aKey.ReadValue(), keys.leftArrowKey.ReadValue());
            float moveY = Mathf.Max(keys.wKey.ReadValue(), keys.upArrowKey.ReadValue())
                        - Mathf.Max(keys.sKey.ReadValue(), keys.downArrowKey.ReadValue());
            keyDir = new Vector2(moveX, moveY);
        }

        Vector2 delta = Vector2.zero;
        if (keyDir != Vector2.zero)
        {
            hasMoveTarget = false;
            pendingMarker = null;
            pendingExit = false;
            delta = keyDir.normalized * (speed * dt);
        }
        else if (hasMoveTarget)
        {
            Vector2 toTarget = moveTarget - position;
            float dist = toTarget.magnitude;
            float arriveDist = (pendingMarker != null || pendingExit) ? reach * 0.72f : 3f;
            if (dist <= arriveDist)
            {
                hasMoveTarget = false;
                if (pendingMarker != null)
                {
                    var targetMarker = pendingMarker;
                    pendingMarker = null;
                    nearby = targetMarker;
                    InteractWithMarker(targetMarker);
                    return;
                }
                if (pendingExit)
                {
                    pendingExit = false;
                    DoExit();
                    return;
                }
            }
            else
            {
                float step = Mathf.Min(dist, speed * dt);
                delta = (toTarget / dist) * step;
            }
        }

        if (delta != Vector2.zero)
        {
            position = ClampGhostPos(position + delta);
            ghost.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            if (Mathf.Abs(delta.x) > 0.01f) ghost.localScale = new Vector3(Mathf.Sign(delta.x), 1f, 1f);
            ghostMoving = true;
            bool vertical = Mathf.Abs(delta.y) > Mathf.Abs(delta.x) * 0.41f;   // 22.5도 기준으로 8방향을 가른다
            bool horizontal = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * 0.41f;
            ghostDirection = !vertical ? 2 : delta.y < 0 ? (horizontal ? 1 : 0) : (horizontal ? 3 : 4);
            RefreshTarget();
        }

        if (!interact) return;
        if (atExit) DoExit();
        else if (nearby != null) InteractWithMarker(nearby);
    }

    void InteractWithMarker(PropMarker marker)
    {
        if (marker == null) return;
        nearby = marker;
        if (marker.Clue.door) EnterRoom(marker.Clue.id, new Vector2(0, -76));
        else Inspect();
    }

    void DoExit()
    {
        if (room == null || room.background.name == location.id) returnToMap();
        else
        {
            var entry = System.Array.Find(rooms, r => r.background.name == location.id);
            var door = entry != null ? System.Array.Find(entry.clues, c => c.door && c.id == room.background.name) : null;
            EnterRoom(location.id, door != null ? door.position + Vector2.down * 58 : new Vector2(0, -76));
        }
    }

    void ConfirmChoice()
    {
        if (inMemoryCinema || choice == 0 || mode == Popup.Close) ClosePopup();
        else if (mode == Popup.Memory) ReadMemory();
        else if (choice == nearby.Clue.answer) OfferMemory();
        else
        {
            cardDescription.text = nearby.Clue.retry;
            TriggerErrorFeedback();
        }
    }

    void RefreshTarget()
    {
        float best = reach;
        nearby = null;
        foreach (var marker in markers)
        {
            float distance = Vector2.Distance(position, marker.Position);
            if (distance > best) continue;
            best = distance;
            nearby = marker;
        }
        atExit = nearby == null && Vector2.Distance(position, exit.anchoredPosition) <= reach;
        bool exitHighlight = atExit || hoveredExit;
        exitText.color = exitHighlight ? Highlight : Cream;
        if (exitPlate != null) exitPlate.color = exitHighlight ? Color.white : new Color(1f, 1f, 1f, 0.72f);
        if (tooltipPlate != null) tooltipPlate.SetActive(!atExit);

        var cards = GameState.Instance != null ? GameState.Instance.CollectedCards : null;
        foreach (var marker in markers)
        {
            bool collected = marker.Prop != null && cards != null && cards.Contains(marker.Prop.card);
            marker.Refresh(marker == nearby, Vector2.Distance(position, marker.Position) <= senseRadius,
                seen.Contains(marker.Clue.id), collected, marker == hoveredMarker);
        }

        PropMarker focus = hoveredMarker != null ? hoveredMarker : nearby;
        bool depleted = GameState.Instance != null && GameState.Instance.SpiritCurrent <= 0;
        if (focus == null)
        {
            if (hoveredExit) tooltipText.text = $"클릭: {exitText.text}";
            else tooltipText.text = atExit ? exitText.text
                : depleted ? "영적능력 소진!   ESC 지도 → 점괘 내리러 가기"
                : "클릭 또는 WASD 이동   물건 클릭으로 조사   ESC 지도";
        }
        else if (focus.Clue.door) tooltipText.text = $"[클릭 / E] {focus.Clue.label} 들어가기";
        else if (focus.Prop != null && cards != null && cards.Contains(focus.Prop.card))
            tooltipText.text = $"[클릭 / E] {focus.Clue.label}  기억 다시 보기";
        else if (focus.Prop != null && seen.Contains(focus.Clue.id))
            tooltipText.text = $"[클릭 / E] {focus.Clue.label}  기억 보기";
        else tooltipText.text = $"[클릭 / E] {focus.Clue.label}  " + (seen.Contains(focus.Clue.id) ? "다시 보기" : "살펴보기");
    }

    void RefreshProgress()
    {
        int count = 0, total = 0;
        foreach (var marker in markers)
        {
            if (marker.Clue.door) continue;
            total++;
            if (seen.Contains(marker.Clue.id)) count++;
        }
        string observed = total > 0 && count == total ? $"<color=#FFE2A1>관찰 {count}/{total}</color>" : $"관찰 {count}/{total}";
        progressText.text = $"{observed}   장면 {GameState.Instance.CollectedCards.Count}";
    }

    void Inspect()
    {
        var clue = nearby.Clue;
        mode = Popup.Close;
        choice = 0;
        OpenPopupCommon();
        cardTitle.text = clue.label;

        // 관찰은 배경의 같은 자리를 원본 배율로 잘라 보여 준다.
        cardImage.sprite = background.sprite;
        if (cardImage.sprite != null) cardImage.SetNativeSize();
        cardImage.rectTransform.anchoredPosition = new Vector2(-Mathf.Clamp(clue.position.x, -240, 240),
                                                               -Mathf.Clamp(clue.position.y, -120, 120));
        if (!string.IsNullOrEmpty(clue.requires) && !seen.Contains(clue.requires))
        {
            cardTitle.text = $"{clue.label}   <color=#B8A9C9>잠김</color>";
            cardDescription.text = clue.blocked;
            UpdateChoiceBar(null);
            return;
        }
        if (!string.IsNullOrEmpty(clue.question) && !seen.Contains(clue.id))
        {
            mode = Popup.Puzzle;
            cardDescription.text = clue.question;
            ShowChoice();
            return;
        }
        OfferMemory();
    }

    void OfferMemory()
    {
        var clue = nearby.Clue;
        var prop = nearby.Prop;
        var state = GameState.Instance;
        mode = Popup.Close;
        choice = 0;
        ResetPopupFeedback();
        cardDescription.text = clue.observation;
        if (seen.Add(clue.id))
        {
            RefreshProgress();
            RefreshTarget();
        }
        if (prop == null)
        {
            UpdateChoiceBar(null);
            return;
        }
        if (state.CollectedCards.Contains(prop.card))
        {
            ShowMemory(newlyUnlocked: false);
            return;
        }
        if (prop.unlockAfter != null && !state.CollectedCards.Contains(prop.unlockAfter.card))
        {
            UpdateChoiceBar($"{prop.unlockAfter.displayName}부터 조사");
            return;
        }
        bool linked = seen.Contains(clue.discountFrom);
        cost = linked ? Mathf.Max(1, prop.spiritCost - linkDiscount) : prop.spiritCost;
        if (linked) cardTitle.text += $"   <color=#FFE2A1>단서 연결  {prop.spiritCost} → {cost}</color>";
        if (state.SpiritCurrent < cost)
        {
            UpdateChoiceBar($"영적능력 부족  {state.SpiritCurrent}/{cost}");
            return;
        }
        mode = Popup.Memory;
        ShowChoice();
    }

    void UpdateChoiceBar(string notice)
    {
        if (choiceButtons == null)
        {
            actionText.text = string.IsNullOrEmpty(notice) ? "[E] 닫기" : $"{notice}    [E] 닫기";
            return;
        }

        if (actionPlate != null) actionPlate.SetActive(false);

        if (mode == Popup.Close)
        {
            string closeLabel = string.IsNullOrEmpty(notice) ? "닫기 [E]" : $"{notice} · 닫기";
            SetChoiceButton(0, true, closeLabel, selected: true);
            for (int i = 1; i < choiceButtons.Length; i++) SetChoiceButton(i, false, "", false);
            return;
        }

        SetChoiceButton(0, true, "닫기", selected: choice == 0);
        if (mode == Popup.Puzzle)
        {
            int len = nearby.Clue.options != null ? nearby.Clue.options.Length : 0;
            for (int i = 0; i < 3; i++)
            {
                if (i < len) SetChoiceButton(i + 1, true, nearby.Clue.options[i], selected: choice == i + 1);
                else SetChoiceButton(i + 1, false, "", false);
            }
        }
        else
        {
            SetChoiceButton(1, true, $"기억 보기 -{cost}", selected: choice == 1);
            for (int i = 2; i < choiceButtons.Length; i++) SetChoiceButton(i, false, "", false);
        }
    }

    void SetChoiceButton(int index, bool active, string label, bool selected)
    {
        choiceButtons[index].gameObject.SetActive(active);
        if (!active) return;
        choiceButtonLabels[index].text = label;
        choiceButtonLabels[index].color = selected ? Ink : Cream;
        var sprite = selected ? choiceSelectedSprite : choiceNormalSprite;
        if (sprite != null)
        {
            choiceButtonImages[index].sprite = sprite;
            choiceButtonImages[index].type = Image.Type.Sliced;
            choiceButtonImages[index].color = Color.white;
        }
        else
        {
            choiceButtonImages[index].color = selected ? Highlight : new Color(0.22f, 0.19f, 0.30f, 1f);
        }
    }

    void ShowChoice()
    {
        string Option(int index, string text) => index == choice ? $"<color=#FFE2A1>[{text}]</color>" : text;
        string options = Option(0, "닫기");
        if (mode == Popup.Puzzle)
        {
            for (int i = 0; i < nearby.Clue.options.Length; i++)
                options += "   " + Option(i + 1, nearby.Clue.options[i]);
        }
        else options += "    " + Option(1, $"기억 보기 -{cost}");
        actionText.text = $"A/D    {options}    E 결정";
        UpdateChoiceBar(null);
    }

    void ReadMemory()
    {
        var state = GameState.Instance;
        if (!state.TrySpendSpirit(cost))
        {
            mode = Popup.Close;
            UpdateChoiceBar("영적능력이 부족하다");
            TriggerErrorFeedback();
            return;
        }
        state.AddCard(nearby.Prop.card);
        RefreshProgress();
        RefreshTarget();
        ShowMemory(newlyUnlocked: true);
    }

    void ShowMemory(bool newlyUnlocked)
    {
        mode = Popup.Close;
        var card = nearby.Prop.card;
        // SmokeTest 호환용으로 기본 팝업 텍스트도 항상 동기화
        cardTitle.text = $"<color=#FFE2A1>기억</color>   {card.title}";
        cardDescription.text = card.description;
        var image = card.image != null ? card.image : nearby.Clue.preview;
        if (image != null)
        {
            cardImage.sprite = image;
            cardImage.SetNativeSize();
            cardImage.rectTransform.anchoredPosition = Vector2.zero;
        }
        actionText.text = "[E] 닫기";
        UpdateChoiceBar(null);

        // 시네마틱 기억 컷신 (레터박스 + 원본 1× 160×120 금테 액자 + 자막 + 신규 해금 시 시안 플래시·Bloom 펄스)
        if (memoryCinema != null)
        {
            inMemoryCinema = true;
            cinemaT = 0f;
            if (cinemaImage != null && image != null)
            {
                cinemaImage.sprite = image;
                cinemaImage.SetNativeSize();
                cinemaImage.rectTransform.anchoredPosition = Vector2.zero;
            }
            if (cinemaTitle != null) cinemaTitle.text = $"<color=#FFE2A1>기억</color>   {card.title}";
            if (cinemaBody != null) cinemaBody.text = card.description;
            if (popupBoxGroup != null) popupBoxGroup.alpha = 0f;
            if (memoryCinemaGroup != null) memoryCinemaGroup.alpha = 0f;
            memoryCinema.SetActive(true);
            memoryCinema.transform.SetAsLastSibling();

            if (newlyUnlocked)
            {
                flashAlpha = 0.42f;
                worldShakeTime = 0.16f;
                worldShakeStrength = 2.5f;
                AtmosphereVolume.PulseBloom(0.55f, 0.48f);
            }
        }
    }

    public string Lead()
    {
        if (!seen.Contains("shirt")) return "욕실에 불이 켜져 있다. 젖은 옷부터 살펴볼까?";
        if (!seen.Contains("laundry_basket")) return "셔츠의 짝을 찾아 세탁실 바구니를 뒤져 보자.";
        if (!seen.Contains("blackbox")) return "주차 영수증   21시 40분 입차. 차에 남은 기록이 있을까?";
        if (!seen.Contains("printer")) return "회사 복사실에서 마지막으로 복사한 문서를 확인해 보자.";
        if (!seen.Contains("desk_drawer")) return "복사한 명함 뒤에 적힌 쪽지. 사무실 서류함 아래 칸이라고 했다.";
        if (!seen.Contains("coat_pocket")) return "남편이 사무실에 두고 간 겉옷도 살펴보자.";
        return "관찰한 물건에서 기억을 볼 수 있다. 제출은 세 장까지.";
    }

    // 지난 프레임에 움직였으면 바라보는 방향의 비행 프레임을 넘기고, 멈췄으면 그 방향 첫 프레임에 선다.
    void AnimateGhost()
    {
        if (ghostBody == null || ghostFlyFrames == null || ghostFlyFrames.Length < ghostFramesPerDirection * 5) return; // 빌더로 연결하기 전 씬에서는 비어 있다
        ghostAnimationTime = ghostMoving ? ghostAnimationTime + Time.deltaTime : 0f;
        int frame = (int)(ghostAnimationTime * ghostFramesPerSecond) % ghostFramesPerDirection;
        ghostBody.sprite = ghostFlyFrames[ghostDirection * ghostFramesPerDirection + frame];
    }
}
