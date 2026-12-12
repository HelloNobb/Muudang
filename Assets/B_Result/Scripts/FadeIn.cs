using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 씬이 시작될 때 검은 화면에서 서서히 밝아진다. 밝아지는 동안에는 클릭을 막는다.
public class FadeIn : MonoBehaviour
{
    public Image cover; // 편집할 때 화면을 가리지 않게 꺼 둔다.
    public float seconds = 0.6f;

    void Awake()
    {
        cover.enabled = true;
    }

    IEnumerator Start()
    {
        yield return null; // 씬 로드로 길어진 첫 프레임은 세지 않는다.
        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            cover.color = new Color(0f, 0f, 0f, 1f - time / seconds);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
