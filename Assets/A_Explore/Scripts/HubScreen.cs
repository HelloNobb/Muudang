using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 점집 화면: 평판에 비례해 문 밖에 손님을 줄 세운다. 의뢰받기를 누르면 맨 앞 손님이 방석까지 걸어오고,
// 무당 시점 화면으로 넘어가 의뢰를 듣는다. 생년월일 쪽지가 뜨면 유령이 쪽지로 빨려 들어가고 지도로 간다.
public class HubScreen : MonoBehaviour
{
    [SerializeField] GameState gameStatePrefab;
    [SerializeField] ScreenFader fader;

    [Header("손님 줄")]
    [SerializeField] RectTransform room;
    [SerializeField] Image customerPrefab;
    [SerializeField] Sprite[] customerSprites;           // 비어 있으면 프리팹 모양 그대로
    [SerializeField] Vector2 queueFront = new Vector2(0, -150); // 맨 앞 손님 위치(화면 중심 기준 픽셀, 문 앞)
    [SerializeField] Vector2 queueSpacing = new Vector2(34, 0);
    [SerializeField] int minCustomers = 1;               // TODO(기획)
    [SerializeField] int reputationPerCustomer = 10;     // TODO(기획): 평판 몇마다 한 명 더
    [SerializeField] int maxCustomers = 6;               // TODO(기획)
    [SerializeField] TMP_Text queueText;

    [Header("의뢰받기")]
    [SerializeField] Button requestButton;
    [SerializeField] RectTransform cushion;
    [SerializeField] Vector2 seatOffset = new Vector2(0, 16); // 방석 기준 손님이 멈출 위치
    [SerializeField] float walkSpeed = 90f;                   // 초당 기준 픽셀

    [Header("의뢰 듣기(무당 시점)")]
    [SerializeField] GameObject requestView;
    [SerializeField] TypingDialogue dialogue;
    [SerializeField] RectTransform note;        // 생년월일 쪽지
    [SerializeField] TMP_Text noteText;
    [SerializeField] RectTransform ghost;       // 쪽지로 빨려 들어가는 유령
    [SerializeField] float notePauseSeconds = 0.8f;
    [SerializeField] float suckSeconds = 1f;
    [SerializeField] float suckSpinDegrees = 540f;

    RectTransform frontCustomer;

    // Boot를 거치지 않고 실행했으면 GameState를 만든다.
    void Awake()
    {
        GameStateLoader.EnsureLoaded(gameStatePrefab);
    }

    // 평판으로 손님 수를 정해 줄을 세우고 의뢰받기 버튼을 연결한다.
    void Start()
    {
        int count = Mathf.Clamp(minCustomers + GameState.Instance.Reputation / Mathf.Max(1, reputationPerCustomer), minCustomers, maxCustomers);
        for (int i = count - 1; i >= 0; i--) // 뒤 손님부터 만들어 앞 손님이 위에 그려지게 한다
        {
            var customer = Instantiate(customerPrefab, room);
            if (customerSprites.Length > 0)
            {
                customer.sprite = customerSprites[Random.Range(0, customerSprites.Length)];
                customer.SetNativeSize();
            }
            customer.rectTransform.anchoredPosition = queueFront + queueSpacing * i;
            if (i == 0) frontCustomer = customer.rectTransform;
        }

        queueText.text = $"줄 선 손님 {count}명";
        requestButton.interactable = count > 0;
        requestButton.onClick.AddListener(() => StartCoroutine(TakeRequest()));
        requestView.SetActive(false);
        dialogue.gameObject.SetActive(false);
        note.gameObject.SetActive(false);
        ghost.gameObject.SetActive(false);
    }

    // 의뢰받기부터 지도로 넘어가기까지의 연출을 순서대로 진행한다.
    IEnumerator TakeRequest()
    {
        requestButton.gameObject.SetActive(false);
        yield return WalkToCushion();

        yield return fader.FadeOut();
        requestView.SetActive(true);
        yield return fader.FadeIn();

        EpisodeData episode = GameState.Instance.CurrentEpisode;
        bool finished = false;
        dialogue.Play(episode.requestLines, () => finished = true);
        yield return new WaitUntil(() => finished);

        noteText.text = $"{episode.clientName}\n{episode.birthDate}";
        note.gameObject.SetActive(true);
        ghost.gameObject.SetActive(true);
        yield return new WaitForSeconds(notePauseSeconds);
        yield return SuckGhostIntoNote();

        yield return fader.FadeOut();
        GameState.Instance.StartEpisode(episode);
        GameFlow.GoTo(Phase.Explore);
    }

    // 맨 앞 손님을 방석까지 정수 픽셀 단위로 걷게 한다.
    IEnumerator WalkToCushion()
    {
        Vector2 seat = cushion.anchoredPosition + seatOffset;
        Vector2 position = frontCustomer.anchoredPosition;
        while (position != seat)
        {
            position = Vector2.MoveTowards(position, seat, walkSpeed * Time.deltaTime);
            frontCustomer.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            yield return null;
        }
    }

    // 유령이 빙글 돌며 작아지면서 점점 빠르게 쪽지로 빨려 들어간다.
    IEnumerator SuckGhostIntoNote()
    {
        Vector2 start = ghost.anchoredPosition;
        for (float time = 0f; time < suckSeconds; time += Time.deltaTime)
        {
            float progress = time / suckSeconds;
            float eased = progress * progress;
            Vector2 position = Vector2.Lerp(start, note.anchoredPosition, eased);
            ghost.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            ghost.localScale = Vector3.one * (1f - eased);
            ghost.localRotation = Quaternion.Euler(0f, 0f, suckSpinDegrees * eased);
            yield return null;
        }
        ghost.gameObject.SetActive(false);
    }
}
