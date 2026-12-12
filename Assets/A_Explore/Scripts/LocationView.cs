using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LocationView : MonoBehaviour
{
    [System.Serializable]
    public struct Clue
    {
        public Sprite preview; // 파일 이름 = 소품 id
        public Vector2 position;
    }

    [SerializeField] Image background;
    [SerializeField] TMP_Text titleText;
    [SerializeField] RectTransform propArea;
    [SerializeField] PropMarker markerPrefab;
    [SerializeField] TMP_Text tooltipText;
    [SerializeField] TMP_Text feedbackText;
    [SerializeField] float feedbackSeconds = 1.5f;
    public Sprite[] rooms;
    public Clue[] clues;

    [Header("유령 탐색")]
    [SerializeField] RectTransform ghost;
    [SerializeField] RectTransform exit;
    [SerializeField] float speed = 180f;
    [SerializeField] float reach = 45f;

    [Header("장면 카드 팝업")]
    [SerializeField] GameObject cardPopup;
    [SerializeField] Image cardImage;
    [SerializeField] TMP_Text cardTitle;
    [SerializeField] TMP_Text cardDescription;

    readonly List<PropMarker> markers = new();
    System.Action returnToMap;
    Vector2 position;
    PropMarker nearby;
    bool atExit;

    public void Show(LocationData location, System.Action onExit)
    {
        gameObject.SetActive(true);
        returnToMap = onExit;
        titleText.text = location.displayName;
        background.sprite = location.background != null ? location.background : System.Array.Find(rooms, art => art.name == location.id);
        foreach (var old in markers) Destroy(old.gameObject);
        markers.Clear();
        foreach (var prop in location.props)
        {
            var clue = System.Array.Find(clues, item => item.preview.name == prop.id);
            Vector2 point = clue.preview != null ? clue.position :
                Vector2.Scale(prop.position - Vector2.one * 0.5f, propArea.rect.size);
            var marker = Instantiate(markerPrefab, propArea);
            marker.Setup(prop, clue.preview, point);
            markers.Add(marker);
        }

        cardPopup.SetActive(false);
        feedbackText.text = "";
        position = new Vector2(0, -88);
        ghost.anchoredPosition = position;
        RefreshTarget();
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        bool interact = keys.eKey.wasPressedThisFrame;
        if (cardPopup.activeSelf)
        {
            if (interact) cardPopup.SetActive(false);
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
        if (atExit) returnToMap();
        else if (nearby != null) Inspect(nearby);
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
        foreach (var marker in markers) marker.Refresh(marker == nearby);

        if (nearby == null)
        {
            tooltipText.text = atExit ? "[E] 지도로 돌아가기" : "WASD 이동    별 근처에서 E 조사    출구에서 E 복귀";
            return;
        }
        var prop = nearby.Prop;
        if (Collected(prop)) tooltipText.text = $"{prop.displayName}  조사 완료";
        else if (Locked(prop)) tooltipText.text = $"{prop.unlockAfter.displayName}부터 조사";
        else tooltipText.text = $"[E] {prop.displayName} 조사    영적능력 -{prop.spiritCost}";
    }

    bool Collected(PropData prop) => GameState.Instance.CollectedCards.Contains(prop.card);
    bool Locked(PropData prop) => prop.unlockAfter != null && !Collected(prop.unlockAfter);

    void Inspect(PropMarker marker)
    {
        var prop = marker.Prop;
        if (Collected(prop) || Locked(prop)) return;
        var state = GameState.Instance;
        if (!state.TrySpendSpirit(prop.spiritCost))
        {
            feedbackText.text = "영적능력이 부족하다";
            CancelInvoke(nameof(HideFeedback));
            Invoke(nameof(HideFeedback), feedbackSeconds);
            return;
        }
        HideFeedback();
        state.AddCard(prop.card);
        cardTitle.text = prop.card.title;
        cardDescription.text = prop.card.description;
        cardImage.sprite = prop.card.image != null ? prop.card.image : marker.Preview;
        cardImage.enabled = cardImage.sprite != null;
        cardPopup.SetActive(true);
        RefreshTarget();
    }

    void HideFeedback() => feedbackText.text = "";
}
