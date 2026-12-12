using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 기억을 읽은 대가를 화면으로 보여 준다. 영적능력이 줄수록 탐색 중인 유령이 흐려지고 시야가 좁아진다.
// 기억을 읽는 순간에는 유령에게서 고리가 퍼지고 줄어든 값이 떠오른다.
public class SpiritToll : MonoBehaviour
{
    public Canvas canvas;
    public Image[] vignette; // 옅은 단계부터
    public Image flash;
    public RawImage ripple;
    public int rippleFrames = 8;
    public TMP_Text floatText;
    public GameObject banner;

    [Range(0f, 1f)] public float minGhostAlpha = 0.3f; // 영적능력이 0일 때 유령이 보이는 정도
    [Range(0f, 1f)] public float maxVignette = 0.55f;  // 가장 어두울 때도 물건이 보이게 한다
    [Range(0f, 1f)] public float flashAlpha = 0.22f;
    public float fadeSeconds = 0.9f;
    public float effectSeconds = 0.7f;
    public float floatSeconds = 1.1f;
    public float bannerSeconds = 3f;

    public float Shown { get; private set; } = 1f; // 화면에 반영된 영적능력 비율. 자동 점검용

    GameState state;
    int spirit;
    CanvasGroup ghost;
    Hud hud;
    float effectTime = 99f, floatTime = 99f, bannerTime = 99f;
    Vector2 floatStart;

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void Start()
    {
        banner.SetActive(false);
        floatText.text = "";
        Apply();
    }

    // 탐색 화면의 유령을 찾는다. 이름은 A의 탐색 점검(ExploreSmokeTest)이 쓰는 것과 같다.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        hud = FindAnyObjectByType<Hud>();
        var view = FindAnyObjectByType<LocationView>(FindObjectsInactive.Include);
        Transform body = view != null ? view.transform.Find("Ghost") : null;
        ghost = body == null ? null : body.TryGetComponent(out CanvasGroup group) ? group : body.gameObject.AddComponent<CanvasGroup>();
        banner.SetActive(false);
        bannerTime = 99f;
    }

    void Update()
    {
        GameState now = GameState.Instance;
        if (now != state)
        {
            state = now;
            spirit = state != null ? state.SpiritCurrent : 0;
            Shown = Ratio();
        }
        if (state != null)
        {
            if (state.SpiritCurrent < spirit) Spend(spirit - state.SpiritCurrent);
            spirit = state.SpiritCurrent;
        }
        Shown = Mathf.MoveTowards(Shown, Ratio(), Time.deltaTime / fadeSeconds);
        effectTime += Time.deltaTime;
        floatTime += Time.deltaTime;
        bannerTime += Time.deltaTime;
        Apply();
    }

    float Ratio() => state == null || state.SpiritMax <= 0 ? 1f : Mathf.Clamp01((float)state.SpiritCurrent / state.SpiritMax);

    void Spend(int amount)
    {
        effectTime = 0f;
        floatTime = 0f;
        floatText.text = $"-{amount}";
        if (hud != null) floatStart = ToCanvas(hud.spiritText.rectTransform.TransformPoint(hud.spiritText.rectTransform.rect.center), hud.GetComponentInParent<Canvas>());
        if (ghost != null) ripple.rectTransform.anchoredPosition = ToCanvas(ghost.transform.position, ghost.GetComponentInParent<Canvas>());
        if (state.SpiritCurrent > 0) return;
        bannerTime = 0f;
        banner.SetActive(true);
        GameAudio.Play("spirit_empty");
    }

    void Apply()
    {
        // 유령과 시야는 탐색 화면에서만 바뀐다.
        float dark = ghost != null ? 1f - Shown : 0f;
        for (int i = 0; i < vignette.Length; i++)
            SetAlpha(vignette[i], Mathf.Clamp01(dark * vignette.Length - i) * maxVignette);
        if (ghost != null)
        {
            float alpha = Mathf.Lerp(minGhostAlpha, 1f, Shown);
            if (state != null && state.SpiritCurrent <= 0) alpha *= 0.75f + 0.25f * Mathf.Sin(Time.time * 5f); // 꺼질 듯 깜빡인다
            ghost.alpha = alpha;
        }

        float t = effectTime / effectSeconds;
        SetAlpha(flash, t < 1f ? flashAlpha * (1f - t) : 0f);
        ripple.enabled = t < 1f && ghost != null;
        int frame = Mathf.Min(rippleFrames - 1, (int)(t * rippleFrames));
        ripple.uvRect = new Rect((float)frame / rippleFrames, 0f, 1f / rippleFrames, 1f);

        float f = floatTime / floatSeconds;
        floatText.enabled = f < 1f && hud != null;
        floatText.rectTransform.anchoredPosition = floatStart + Vector2.down * (10f + 12f * f);
        floatText.alpha = 1f - f * f;

        if (banner.activeSelf && bannerTime > bannerSeconds) banner.SetActive(false);
    }

    static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }

    // 다른 캔버스에 있는 점을 이 캔버스의 가운데 기준 좌표로 옮긴다.
    Vector2 ToCanvas(Vector3 world, Canvas source)
    {
        Camera from = source == null || source.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : source.rootCanvas.worldCamera;
        Camera to = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(from, world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screen, to, out Vector2 local);
        return local;
    }
}
