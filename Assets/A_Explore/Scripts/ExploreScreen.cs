using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Explore 씬 진행: 지도와 장소 화면 전환, 제한 시간, 점괘 내리러 가기. 씬만 단독 실행하면 GameState도 만든다.
public class ExploreScreen : MonoBehaviour
{
    [SerializeField] GameState gameStatePrefab;

    [Header("지도 화면")]
    [SerializeField] GameObject mapPanel;
    [SerializeField] RectTransform mapArea;
    [SerializeField] Button locationButtonPrefab;
    [SerializeField] Button submitButton;

    [Header("장소 화면")]
    [SerializeField] LocationView locationView;
    [SerializeField] Button backButton;

    [Header("타이머")]
    [SerializeField] TMP_Text timerText;
    [SerializeField] GameObject timeWarning;
    [SerializeField] float warningSeconds = 10f;

    float remainingSeconds;
    bool finished;

    // Boot를 거치지 않고 실행했으면 GameState를 만들고 첫 에피소드를 시작한다.
    void Awake()
    {
        if (GameState.Instance != null) return;
        Instantiate(gameStatePrefab);
        GameState.Instance.StartEpisode(GameState.Instance.Episodes[0]);
    }

    // 에피소드 장소를 지도 위치에 버튼으로 깔고 지도 화면으로 시작한다.
    void Start()
    {
        var episode = GameState.Instance.CurrentEpisode;
        remainingSeconds = episode.timeLimitSeconds;

        foreach (var location in episode.locations)
        {
            var locationButton = Instantiate(locationButtonPrefab, mapArea);
            ((RectTransform)locationButton.transform).anchorMin = location.mapPosition;
            ((RectTransform)locationButton.transform).anchorMax = location.mapPosition;
            locationButton.GetComponentInChildren<TMP_Text>().text = location.displayName;
            locationButton.onClick.AddListener(() => OpenLocation(location));
        }

        backButton.onClick.AddListener(ShowMap);
        submitButton.onClick.AddListener(GoToSubmit);
        timeWarning.SetActive(false);
        ShowMap();
    }

    // 남은 시간을 줄이고, 경고를 켜고, 0이 되면 Submit으로 보낸다.
    void Update()
    {
        if (finished) return;
        remainingSeconds -= Time.deltaTime;
        timerText.text = $"남은 시간 {Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds))}";
        timeWarning.SetActive(remainingSeconds <= warningSeconds);
        if (remainingSeconds <= 0f) GoToSubmit();
    }

    // 지도 화면을 끄고 장소 화면을 연다.
    void OpenLocation(LocationData location)
    {
        mapPanel.SetActive(false);
        locationView.Show(location);
    }

    // 장소 화면을 끄고 지도 화면으로 돌아온다.
    void ShowMap()
    {
        locationView.gameObject.SetActive(false);
        mapPanel.SetActive(true);
    }

    // 모은 카드를 가지고 Submit으로 한 번만 이동한다.
    void GoToSubmit()
    {
        if (finished) return;
        finished = true;
        GameFlow.GoTo(Phase.Submit);
    }
}
