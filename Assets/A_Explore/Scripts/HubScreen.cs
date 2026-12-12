using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 점집 화면: 평판에 비례해 손님을 줄 세우고, 의뢰받기를 누르면 맨 앞 손님이 방석까지 걸어와
// 비주얼노벨식으로 의뢰를 듣는다. 질문을 보여 준 뒤 지도 펼치기로 Explore에 간다.
public class HubScreen : MonoBehaviour
{
    [SerializeField] GameState gameStatePrefab;

    [Header("손님 줄")]
    [SerializeField] RectTransform room;
    [SerializeField] Image customerPrefab;
    [SerializeField] Sprite[] customerSprites;           // 비어 있으면 프리팹 모양 그대로
    [SerializeField] Vector2 queueFront = new Vector2(250, -125); // 맨 앞 손님 위치(화면 중심 기준 픽셀)
    [SerializeField] Vector2 queueSpacing = new Vector2(0, 40);
    [SerializeField] int minCustomers = 1;               // TODO(기획)
    [SerializeField] int reputationPerCustomer = 10;     // TODO(기획): 평판 몇마다 한 명 더
    [SerializeField] int maxCustomers = 6;               // TODO(기획)
    [SerializeField] TMP_Text queueText;

    [Header("의뢰받기")]
    [SerializeField] Button requestButton;
    [SerializeField] RectTransform cushion;
    [SerializeField] Vector2 seatOffset = new Vector2(0, 16); // 방석 기준 손님이 멈출 위치
    [SerializeField] float walkSpeed = 90f;                   // 초당 기준 픽셀

    [Header("의뢰 듣기")]
    [SerializeField] VisualNovelDialogue dialogue;
    [SerializeField] GameObject questionRoot; // 질문과 지도 펼치기 버튼을 함께 담는다
    [SerializeField] TMP_Text questionText;
    [SerializeField] Button mapButton;

    RectTransform frontCustomer;
    Vector2 walkPosition;
    bool walking;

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
        requestButton.onClick.AddListener(StartWalking);
        mapButton.onClick.AddListener(OpenMap);
        dialogue.gameObject.SetActive(false);
        questionRoot.SetActive(false);
    }

    // 맨 앞 손님을 방석 쪽으로 걷게 하고, 도착하면 의뢰 대사를 시작한다.
    void Update()
    {
        if (!walking) return;
        Vector2 seat = cushion.anchoredPosition + seatOffset;
        walkPosition = Vector2.MoveTowards(walkPosition, seat, walkSpeed * Time.deltaTime);
        frontCustomer.anchoredPosition = new Vector2(Mathf.Round(walkPosition.x), Mathf.Round(walkPosition.y));
        if (walkPosition != seat) return;
        walking = false;
        requestButton.gameObject.SetActive(false);
        dialogue.Play(GameState.Instance.CurrentEpisode.requestLines, ShowQuestion);
    }

    // 의뢰받기를 한 번만 받는다.
    void StartWalking()
    {
        requestButton.interactable = false;
        walkPosition = frontCustomer.anchoredPosition;
        walking = true;
    }

    // 의뢰 대사가 끝나면 질문을 크게 보여 준다.
    void ShowQuestion()
    {
        questionText.text = GameState.Instance.CurrentEpisode.question;
        questionRoot.SetActive(true);
    }

    // 에피소드를 새로 시작해 카드·영적능력을 초기화하고 지도로 간다.
    void OpenMap()
    {
        GameState.Instance.StartEpisode(GameState.Instance.CurrentEpisode);
        GameFlow.GoTo(Phase.Explore);
    }
}
