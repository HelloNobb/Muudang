using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 4컷 만화를 한 칸씩 보여준 뒤 게임을 시작한다. 클릭하면 바로 다음 칸으로 넘어간다.
public class IntroScreen : MonoBehaviour, IPointerClickHandler
{
    public GameObject[] pages; // 자식 순서가 칸 순서다. 칸은 꺼진 채로 둔다.
    public GameObject logo;
    public Button skipButton;
    public AudioSource popSound;
    public float panelSeconds = 2f;
    public float pageEndSeconds = 3f;

    static readonly int[] PopOffsets = { -8, 3, -1, 0 }; // 픽셀이 뭉개지지 않게 크기 대신 위치로 튕긴다.
    const float PopStepSeconds = 0.05f;

    bool clicked;

    void Start()
    {
        skipButton.onClick.AddListener(StartGame);
        StartCoroutine(Play());
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        clicked = true;
    }

    IEnumerator Play()
    {
        foreach (GameObject page in pages)
        {
            page.SetActive(true);
            int count = page.transform.childCount;
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(Pop((RectTransform)page.transform.GetChild(i)));
                yield return WaitOrClick(i < count - 1 ? panelSeconds : pageEndSeconds);
            }
            page.SetActive(false);
        }
        logo.SetActive(true);
        yield return WaitOrClick(pageEndSeconds);
        StartGame();
    }

    // 칸을 켜고 위아래로 살짝 튕긴다.
    IEnumerator Pop(RectTransform panel)
    {
        Vector2 home = panel.anchoredPosition;
        panel.gameObject.SetActive(true);
        popSound.Play();
        foreach (int offset in PopOffsets)
        {
            panel.anchoredPosition = home + Vector2.up * offset;
            yield return new WaitForSeconds(PopStepSeconds);
        }
    }

    IEnumerator WaitOrClick(float seconds)
    {
        clicked = false;
        for (float time = 0f; time < seconds && !clicked; time += Time.deltaTime) yield return null;
    }

    void StartGame()
    {
        GameFlow.GoTo(Phase.Boot);
    }
}
