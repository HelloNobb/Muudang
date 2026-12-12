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

    [Header("관찰과 기억")]
    [SerializeField] GameObject cardPopup;
    [SerializeField] Image cardImage;
    [SerializeField] TMP_Text cardTitle;
    [SerializeField] TMP_Text cardDescription;
    [SerializeField] TMP_Text actionText;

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

    public void Show(LocationData selected, System.Action onExit)
    {
        gameObject.SetActive(true);
        location = selected;
        returnToMap = onExit;
        EnterRoom(location.id, new Vector2(0, -76));
    }

    void EnterRoom(string id, Vector2 spawn)
    {
        room = System.Array.Find(rooms, r => r.background.name == id);
        bool main = id == location.id;
        titleText.text = room != null ? room.title : location.displayName;
        exitText.text = main ? "지도로 [E]" : "거실로 [E]";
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

        cardPopup.SetActive(false);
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
        var keys = Keyboard.current;
        if (keys == null) return;
        bool interact = keys.eKey.wasPressedThisFrame;
        if (cardPopup.activeSelf)
        {
            if (mode != Popup.Close)
            {
                int step = keys.dKey.wasPressedThisFrame ? 1 : keys.aKey.wasPressedThisFrame ? -1 : 0;
                if (step != 0)
                {
                    int last = mode == Popup.Puzzle ? nearby.Clue.options.Length : 1;
                    choice = Mathf.Clamp(choice + step, 0, last);
                    ShowChoice();
                }
            }
            if (interact)
            {
                if (choice == 0 || mode == Popup.Close) cardPopup.SetActive(false);
                else if (mode == Popup.Memory) ReadMemory();
                else if (choice == nearby.Clue.answer) OfferMemory();
                else cardDescription.text = nearby.Clue.retry;
            }
            return;
        }

        var direction = new Vector2(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                                    keys.wKey.ReadValue() - keys.sKey.ReadValue());
        if (direction != Vector2.zero)
        {
            position += direction.normalized * (speed * Time.deltaTime);
            var limit = (propArea.rect.size - ghost.rect.size) * 0.5f;
            position.x = Mathf.Clamp(position.x, -limit.x, limit.x);
            position.y = Mathf.Clamp(position.y, -limit.y + 26, limit.y - 22);
            ghost.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            if (direction.x != 0) ghost.localScale = new Vector3(Mathf.Sign(direction.x), 1, 1);
            RefreshTarget();
        }

        if (!interact) return;
        if (atExit)
        {
            if (room == null || room.background.name == location.id) returnToMap();
            else
            {
                var entry = System.Array.Find(rooms, r => r.background.name == location.id);
                var door = System.Array.Find(entry.clues, c => c.door && c.id == room.background.name);
                EnterRoom(location.id, door.position + Vector2.down * 58);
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
        foreach (var marker in markers)
            marker.Refresh(marker == nearby, Vector2.Distance(position, marker.Position) <= senseRadius, seen.Contains(marker.Clue.id));

        if (nearby == null)
            tooltipText.text = atExit ? exitText.text : "WASD 이동    물건 가까이에서 E 살펴보기";
        else if (nearby.Clue.door) tooltipText.text = $"[E] {nearby.Clue.label} 들어가기";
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
        progressText.text = $"관찰 {count}/{total}   장면 {GameState.Instance.CollectedCards.Count}";
    }

    void Inspect()
    {
        var clue = nearby.Clue;
        mode = Popup.Close;
        choice = 0;
        cardPopup.SetActive(true);
        cardTitle.text = clue.label;
        actionText.text = "[E] 닫기";

        // 관찰은 배경의 같은 자리를 원본 배율로 잘라 보여 준다.
        cardImage.sprite = background.sprite;
        cardImage.SetNativeSize();
        cardImage.rectTransform.anchoredPosition = new Vector2(-Mathf.Clamp(clue.position.x, -240, 240),
                                                               -Mathf.Clamp(clue.position.y, -120, 120));
        if (!string.IsNullOrEmpty(clue.requires) && !seen.Contains(clue.requires))
        {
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
            return;
        }
        state.AddCard(nearby.Prop.card);
        RefreshProgress();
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
        if (!seen.Contains("printer")) return "회사에서 마지막으로 인쇄한 문서를 확인해 보자.";
        if (!seen.Contains("desk_drawer")) return "복사한 명함 뒤에 적힌 쪽지. 서류함 아래 칸이라고 했다.";
        if (!seen.Contains("coat_pocket")) return "남편이 회사에 두고 간 겉옷도 살펴보자.";
        return "관찰한 물건에서 기억을 볼 수 있다. 제출은 세 장까지.";
    }
}
