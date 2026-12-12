using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 화면을 덮는 검은 이미지의 투명도로 페이드 아웃·인을 한다. 씬이 열리면 검은 화면에서 밝아진다.
[RequireComponent(typeof(Image))]
public class ScreenFader : MonoBehaviour
{
    [SerializeField] float seconds = 0.5f;

    Image cover;

    // 덮개 이미지를 캐싱한다.
    void Awake()
    {
        cover = GetComponent<Image>();
    }

    // 씬이 열리면 밝아진다.
    void Start()
    {
        StartCoroutine(FadeIn());
    }

    // 화면을 검게 덮는다.
    public IEnumerator FadeOut()
    {
        return Fade(0f, 1f);
    }

    // 검은 화면을 걷어 낸다.
    public IEnumerator FadeIn()
    {
        return Fade(1f, 0f);
    }

    // 덮개 투명도를 from에서 to로 바꾼다. 화면이 덮여 있는 동안은 클릭을 막는다.
    IEnumerator Fade(float from, float to)
    {
        cover.raycastTarget = true;
        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            SetAlpha(Mathf.Lerp(from, to, time / seconds));
            yield return null;
        }
        SetAlpha(to);
        cover.raycastTarget = to > 0f;
    }

    // 덮개 투명도를 바꾼다.
    void SetAlpha(float alpha)
    {
        Color color = cover.color;
        color.a = alpha;
        cover.color = color;
    }
}
