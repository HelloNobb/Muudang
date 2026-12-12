using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Explore 씬 진행: 지도와 장소 화면 전환, 제한 시간, 점괘 내리러 가기. 씬만 단독 실행하면 GameState도 만든다.
public class ExploreScreen : MonoBehaviour
{
    [SerializeField] GameState gameStatePrefab;

    [Header("지도 화면")]
    [SerializeField] GameObject mapPanel;
    [SerializeField] MapView mapView;
    [SerializeField] Button submitButton;
    [SerializeField] TMP_Text journal;

    [Header("장소 화면")]
    [SerializeField] LocationView locationView;

    [Header("연출 에셋")]
    [SerializeField] Sprite lanternGlowSprite;
    [SerializeField] Sprite godRaySprite;

    [Header("타이머")]
    [SerializeField] TMP_Text timerText;
    [SerializeField] GameObject timeWarning;
    [SerializeField] float warningSeconds = 10f;

    [SerializeField] float demoSeconds = 180f;

    float remainingSeconds;
    bool finished;
    bool confirmEmpty;
    bool spiritDepleted;
    TMP_Text submitLabel;
    string submitText;
    GameObject spiritBanner;
    TMP_Text spiritBannerText;
    ExploreAmbience mapAmbience;

    // Boot를 거치지 않고 실행했으면 GameState를 만들고 첫 에피소드를 시작한다.
    void Awake()
    {
        GameStateLoader.EnsureLoaded(gameStatePrefab);
    }

    // 에피소드 장소를 지도에 놓고 지도 화면으로 시작한다.
    void Start()
    {
        var episode = GameState.Instance.CurrentEpisode;
        remainingSeconds = episode.id == "ep1" && demoSeconds > 0 ? demoSeconds : episode.timeLimitSeconds;

        mapView.Setup(episode.locations, OpenLocation);
        submitLabel = submitButton.GetComponentInChildren<TMP_Text>();
        submitText = submitLabel.text;
        submitButton.onClick.AddListener(RequestSubmit);
        timeWarning.SetActive(false);
        BuildSpiritBanner();
        if (mapPanel != null)
        {
            mapAmbience = ExploreAmbience.Attach(mapPanel.transform, 0, lanternGlowSprite, godRaySprite);
            mapAmbience.SetMood(ExploreAmbience.Mood.Town);
        }
        GameState.Instance.OnSpiritDepleted += OnSpiritDepleted;
        if (GameState.Instance.SpiritCurrent <= 0) OnSpiritDepleted();
        ShowMap();
    }

    void OnDestroy()
    {
        if (GameState.Instance != null) GameState.Instance.OnSpiritDepleted -= OnSpiritDepleted;
    }

    void BuildSpiritBanner()
    {
        var go = new GameObject("SpiritDepletedBanner", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(transform, false);
        rect.sizeDelta = new Vector2(316f, 22f);
        rect.anchoredPosition = new Vector2(0f, 118f);
        var bg = go.GetComponent<Image>();
        if (timerText != null && timerText.transform.parent != null && timerText.transform.parent.TryGetComponent(out Image plateImg))
        {
            bg.sprite = plateImg.sprite;
            bg.type = plateImg.type;
            bg.color = Color.white;
        }
        else bg.color = new Color(0.16f, 0.12f, 0.22f, 0.95f);
        bg.raycastTarget = false;

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var textRect = (RectTransform)textGo.transform;
        textRect.SetParent(rect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8f, 0f);
        textRect.offsetMax = new Vector2(-8f, 0f);
        spiritBannerText = textGo.GetComponent<TextMeshProUGUI>();
        if (timerText != null && timerText.font != null) spiritBannerText.font = timerText.font;
        spiritBannerText.fontSize = 12;
        spiritBannerText.color = new Color32(255, 246, 230, 255);
        spiritBannerText.alignment = TextAlignmentOptions.Center;
        spiritBannerText.raycastTarget = false;
        spiritBanner = go;
        spiritBanner.SetActive(false);
    }

    void OnSpiritDepleted()
    {
        spiritDepleted = true;
        RefreshSpiritBanner();
    }

    void RefreshSpiritBanner()
    {
        if (spiritBanner == null) return;
        spiritBanner.SetActive(spiritDepleted);
        if (!spiritDepleted) return;
        spiritBannerText.text = mapPanel.activeSelf
            ? "<color=#FFD37A>영적능력 소진!</color>  모은 장면으로 점괘를 내리러 가자"
            : "<color=#FFD37A>영적능력 소진!</color>  ESC로 지도에 나가 점괘를 내리자";
    }

    // 남은 시간을 줄이고, 경고를 켜고, 0이 되면 Submit으로 보낸다.
    void Update()
    {
        if (finished) return;
        remainingSeconds -= Time.deltaTime;
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds));
        timerText.text = $"남은 시간 {seconds / 60}:{seconds % 60:00}";
        timeWarning.SetActive(remainingSeconds <= warningSeconds);
        if (remainingSeconds <= 0f)
        {
            GoToSubmit();
            return;
        }

        if (!mapPanel.activeSelf) return;
        var keys = Keyboard.current;
        if (keys == null) return;
        if (confirmEmpty && keys.escapeKey.wasPressedThisFrame)
        {
            ShowMap();
            return;
        }
        var locations = GameState.Instance?.CurrentEpisode?.locations;
        if (locations == null) return;
        if (keys.digit1Key.wasPressedThisFrame && locations.Count > 0 && !IsLocationDone(locations[0])) OpenLocation(locations[0]);
        else if (keys.digit2Key.wasPressedThisFrame && locations.Count > 1 && !IsLocationDone(locations[1])) OpenLocation(locations[1]);
        else if (keys.digit3Key.wasPressedThisFrame && locations.Count > 2 && !IsLocationDone(locations[2])) OpenLocation(locations[2]);
    }

    static bool IsLocationDone(LocationData location)
    {
        var cards = GameState.Instance?.CollectedCards;
        return cards != null && location.props.Count > 0 && location.props.TrueForAll(p => cards.Contains(p.card));
    }

    // 지도 화면을 끄고 장소 화면을 연다.
    void OpenLocation(LocationData location)
    {
        mapPanel.SetActive(false);
        locationView.Show(location, ShowMap);
        RefreshSpiritBanner();
    }

    // 장소 화면을 끄고 지도 화면으로 돌아온다.
    void ShowMap()
    {
        locationView.gameObject.SetActive(false);
        mapPanel.SetActive(true);
        confirmEmpty = false;
        submitLabel.text = submitText;
        var state = GameState.Instance;
        string lead = spiritDepleted
            ? "<color=#FFD37A>영적능력이 모두 소진됐다.</color> 모은 장면으로 점괘를 내려 보자!"
            : state.CurrentEpisode.id == "ep1" ? locationView.Lead() : "조사할 장소를 선택하세요.";
        int count = state.CollectedCards.Count;
        string tip = count == 0 ? "    건물 클릭 → 물건 클릭으로 조사·기억 보기" : "";
        journal.text = $"<color=#FFE2A1>조사 수첩    장면 {count}장{tip}</color>\n{lead}";
        RefreshSpiritBanner();
    }

    void RequestSubmit()
    {
        if (GameState.Instance.CollectedCards.Count == 0 && !confirmEmpty)
        {
            confirmEmpty = true;
            submitLabel.text = "장면 없이 가기";
            journal.text = "<color=#FFE2A1>모은 장면이 없어요. 지금 떠나면 탐색이 끝납니다.</color>\n장소로 들어가 물건을 클릭해 조사하고 기억을 모으세요.";
            return;
        }
        GoToSubmit();
    }

    // 모은 카드를 가지고 Submit으로 한 번만 이동한다.
    void GoToSubmit()
    {
        if (finished) return;
        finished = true;
        GameFlow.GoTo(Phase.Submit);
    }
}
