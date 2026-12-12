using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 시작화면. 새 게임을 누르면 인트로 컷신을 틀고, 인트로가 끝나면 게임이 시작된다.
public class TitleScreen : MonoBehaviour
{
    public IntroScreen intro;
    public Button startButton;
    public Button quitButton;
    public ScreenFader fader;
    public float fadeSeconds = 0.5f;
    public RectTransform logo;
    public float logoBob = 2f; // 로고가 천천히 오르내리는 폭(픽셀)
    public float logoPeriod = 7f;

    Vector2 logoHome;

    void Start()
    {
        logoHome = logo.anchoredPosition;
        startButton.onClick.AddListener(() => fader.StartCoroutine(PlayIntro())); // 이 화면이 꺼져도 끊기지 않게 덮개에서 돌린다.
        quitButton.onClick.AddListener(() => Application.Quit());
    }

    void Update()
    {
        logo.anchoredPosition = logoHome + Vector2.up * (logoBob * Mathf.Sin(Time.time * 2f * Mathf.PI / logoPeriod));
    }

    IEnumerator PlayIntro()
    {
        yield return fader.Fade(1f, fadeSeconds);
        gameObject.SetActive(false);
        intro.gameObject.SetActive(true);
        yield return fader.Fade(0f, fadeSeconds);
    }

    // 마우스 위치를 area의 왼쪽 아래에서 잰 픽셀로 바꾼다. 마우스가 없거나 화면 밖이면 false.
    public static bool TryGetCursor(RectTransform area, out Vector2 position)
    {
        position = default;
        if (Mouse.current == null) return false;
        Canvas canvas = area.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, Mouse.current.position.ReadValue(), camera, out Vector2 local)) return false;
        position = local - area.rect.min;
        return area.rect.Contains(local);
    }
}
