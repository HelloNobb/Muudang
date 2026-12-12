using System.Collections.Generic;
using TMPro;
using UnityEngine;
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
    [SerializeField] Image background;
    [SerializeField] TMP_Text titleText;
    [SerializeField] RectTransform propArea;
    [SerializeField] PropMarker markerPrefab;
    [SerializeField] TMP_Text tooltipText;
    [SerializeField] TMP_Text exitText;
    [SerializeField] TMP_Text progressText;

    [Header("유령 탐색")]
    [SerializeField] RectTransform ghost;
    [SerializeField] RectTransform exit;
    [SerializeField] float speed = 180f;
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

    static readonly Color Cream = new Color32(255, 246, 230, 255);
    static readonly Color Highlight = new Color32(255, 226, 161, 255);
    static readonly Color Coral = new Color32(255, 158, 138, 255);

    readonly List<PropMarker> markers = new();
    readonly HashSet<string> seen = new();
    System.Action returnToMap;
    LocationData location;
    Room room;
    Vector2 position;
    PropMarker nearby;
    enum Popup { Close, Puzzle, Memory }
    Popup mode;
    bool atExit;
    int choice, cost;
    Image roomFade;
    float fadeAlpha;
    RectTransform popupBox, popupFrame;
    Vector2 popupBoxBasePos, popupFrameBasePos;
    float shakeTime;
    int ghostDirection;
    bool ghostMoving;
    float ghostAnimationTime;

    void EnsureVisuals()
    {
        if (popupBox == null && cardPopup != null)
        {
            popupBox = cardPopup.transform.Find("Box") as RectTransform;
            if (popupBox != null) popupBoxBasePos = popupBox.anchoredPosition;
            popupFrame = cardPopup.transform.Find("BoxFrame") as RectTransform;
            if (popupFrame != null) popupFrameBasePos = popupFrame.anchoredPosition;
        }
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
    }

    void ResetPopupFeedback()
    {
        shakeTime = 0f;
        if (popupBox != null) popupBox.anchoredPosition = popupBoxBasePos;
        if (popupFrame != null) popupFrame.anchoredPosition = popupFrameBasePos;
        cardDescription.color = Cream;
    }

    void ClosePopup()
    {
        ResetPopupFeedback();
        cardPopup.SetActive(false);
    }

    void TriggerErrorFeedback()
    {
        shakeTime = 0.16f;
        cardDescription.color = Coral;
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
        background.sprite = main && location.background != null ? location.background : room?.background;
        foreach (var old in markers) Destroy(old.gameObject);
        markers.Clear();

        if (room != null)
        {
            foreach (var clue in room.clues)
                AddMarker(clue, location.props.Find(prop => prop.id == clue.id));
        }
        // 별도 원화가 없는 에피소드는 데이터에 저장된 소품 위치를 사용한다.
        if (main)
            foreach (var prop in location.props)
                if (!System.Array.Exists(rooms, r => System.Array.Exists(r.clues, c => c.id == prop.id)))
                    AddMarker(new Clue { id = prop.id, label = prop.displayName,
                        position = Vector2.Scale(prop.position - Vector2.one * 0.5f, propArea.rect.size) }, prop);

        ClosePopup();
        fadeAlpha = 0.45f;
        roomFade.color = new Color(0.08f, 0.06f, 0.12f, fadeAlpha);
        position = spawn;
        ghost.anchoredPosition = spawn;
        RefreshTarget();
        RefreshProgress();
    }

    void AddMarker(Clue clue, PropData prop)
    {
        var marker = Instantiate(markerPrefab, propArea);
        marker.Setup(clue, prop);
        markers.Add(marker);
    }

    void Update()
    {
        AnimateGhost();
        ghostMoving = false;
        if (fadeAlpha > 0f && roomFade != null)
        {
            fadeAlpha = Mathf.Max(0f, fadeAlpha - Time.deltaTime * 3f);
            roomFade.color = new Color(0.08f, 0.06f, 0.12f, fadeAlpha);
        }
        if (shakeTime > 0f)
        {
            shakeTime = Mathf.Max(0f, shakeTime - Time.deltaTime);
            var delta = new Vector2(shakeTime > 0f ? Mathf.Round(Mathf.Sin(shakeTime * 75f) * 3f) : 0f, 0f);
            if (popupBox != null) popupBox.anchoredPosition = popupBoxBasePos + delta;
            if (popupFrame != null) popupFrame.anchoredPosition = popupFrameBasePos + delta;
        }

        var keys = Keyboard.current;
        if (keys == null) return;
        bool interact = keys.eKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame;
        if (cardPopup.activeSelf)
        {
            if (keys.escapeKey.wasPressedThisFrame)
            {
                ClosePopup();
                return;
            }
            if (mode != Popup.Close)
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
            if (interact)
            {
                if (choice == 0 || mode == Popup.Close) ClosePopup();
                else if (mode == Popup.Memory) ReadMemory();
                else if (choice == nearby.Clue.answer) OfferMemory();
                else
                {
                    cardDescription.text = nearby.Clue.retry;
                    TriggerErrorFeedback();
                }
            }
            return;
        }

        if (keys.escapeKey.wasPressedThisFrame)
        {
            returnToMap?.Invoke();
            return;
        }

        float moveX = Mathf.Max(keys.dKey.ReadValue(), keys.rightArrowKey.ReadValue())
                    - Mathf.Max(keys.aKey.ReadValue(), keys.leftArrowKey.ReadValue());
        float moveY = Mathf.Max(keys.wKey.ReadValue(), keys.upArrowKey.ReadValue())
                    - Mathf.Max(keys.sKey.ReadValue(), keys.downArrowKey.ReadValue());
        var direction = new Vector2(moveX, moveY);
        if (direction != Vector2.zero)
        {
            position += direction.normalized * (speed * Time.deltaTime);
            var limit = (propArea.rect.size - ghost.rect.size) * 0.5f;
            position.x = Mathf.Clamp(position.x, -limit.x, limit.x);
            position.y = Mathf.Clamp(position.y, -limit.y + 26, limit.y - 22);
            ghost.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            if (direction.x != 0) ghost.localScale = new Vector3(Mathf.Sign(direction.x), 1, 1);
            ghostMoving = true;
            ghostDirection = direction.y < 0 ? (direction.x != 0 ? 1 : 0) : direction.y > 0 ? (direction.x != 0 ? 3 : 4) : 2;
            RefreshTarget();
        }

        if (!interact) return;
        if (atExit)
        {
            if (room == null || room.background.name == location.id) returnToMap();
            else
            {
                var entry = System.Array.Find(rooms, r => r.background.name == location.id);
                var door = entry != null ? System.Array.Find(entry.clues, c => c.door && c.id == room.background.name) : null;
                EnterRoom(location.id, door != null ? door.position + Vector2.down * 58 : new Vector2(0, -76));
            }
        }
        else if (nearby != null)
        {
            if (nearby.Clue.door) EnterRoom(nearby.Clue.id, new Vector2(0, -76));
            else Inspect();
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
        exitText.color = atExit ? Highlight : Cream;
        var cards = GameState.Instance != null ? GameState.Instance.CollectedCards : null;
        foreach (var marker in markers)
        {
            bool collected = marker.Prop != null && cards != null && cards.Contains(marker.Prop.card);
            marker.Refresh(marker == nearby, Vector2.Distance(position, marker.Position) <= senseRadius,
                seen.Contains(marker.Clue.id), collected);
        }

        if (nearby == null)
            tooltipText.text = atExit ? exitText.text : "WASD 이동   E 살펴보기   ESC 지도";
        else if (nearby.Clue.door) tooltipText.text = $"[E] {nearby.Clue.label} 들어가기";
        else if (nearby.Prop != null && cards != null && cards.Contains(nearby.Prop.card))
            tooltipText.text = $"[E] {nearby.Clue.label}  기억 다시 보기";
        else if (nearby.Prop != null && seen.Contains(nearby.Clue.id))
            tooltipText.text = $"[E] {nearby.Clue.label}  기억 보기";
        else tooltipText.text = $"[E] {nearby.Clue.label}  " + (seen.Contains(nearby.Clue.id) ? "다시 보기" : "살펴보기");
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
        ResetPopupFeedback();
        cardPopup.SetActive(true);
        cardTitle.text = clue.label;
        actionText.text = "[E] 닫기";

        // 관찰은 배경의 같은 자리를 원본 배율로 잘라 보여 준다.
        cardImage.sprite = background.sprite;
        if (cardImage.sprite != null) cardImage.SetNativeSize();
        cardImage.rectTransform.anchoredPosition = new Vector2(-Mathf.Clamp(clue.position.x, -240, 240),
                                                               -Mathf.Clamp(clue.position.y, -120, 120));
        if (!string.IsNullOrEmpty(clue.requires) && !seen.Contains(clue.requires))
        {
            cardTitle.text = $"{clue.label}   <color=#B8A9C9>잠김</color>";
            cardDescription.text = clue.blocked;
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
        actionText.text = "[E] 닫기";
        cardDescription.text = clue.observation;
        if (seen.Add(clue.id))
        {
            RefreshProgress();
            RefreshTarget();
        }
        if (prop == null) return;
        if (state.CollectedCards.Contains(prop.card))
        {
            ShowMemory();
            return;
        }
        if (prop.unlockAfter != null && !state.CollectedCards.Contains(prop.unlockAfter.card))
        {
            actionText.text = $"{prop.unlockAfter.displayName}부터 조사    [E] 닫기";
            return;
        }
        bool linked = seen.Contains(clue.discountFrom);
        cost = linked ? Mathf.Max(1, prop.spiritCost - linkDiscount) : prop.spiritCost;
        if (linked) cardTitle.text += $"   <color=#FFE2A1>단서 연결  {prop.spiritCost} → {cost}</color>";
        if (state.SpiritCurrent < cost)
        {
            actionText.text = $"영적능력 부족  {state.SpiritCurrent}/{cost}    [E] 닫기";
            return;
        }
        mode = Popup.Memory;
        ShowChoice();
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
    }

    void ReadMemory()
    {
        var state = GameState.Instance;
        if (!state.TrySpendSpirit(cost))
        {
            mode = Popup.Close;
            actionText.text = "영적능력이 부족하다    [E] 닫기";
            TriggerErrorFeedback();
            return;
        }
        state.AddCard(nearby.Prop.card);
        RefreshProgress();
        RefreshTarget();
        ShowMemory();
    }

    void ShowMemory()
    {
        mode = Popup.Close;
        var card = nearby.Prop.card;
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
