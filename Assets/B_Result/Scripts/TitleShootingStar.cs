using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 가끔 별똥별이 떨어진다. 달을 누르면 바로 하나 떨어진다.
public class TitleShootingStar : MonoBehaviour, IPointerClickHandler
{
    public Image streak;
    public Vector2 interval = new Vector2(9f, 18f);
    public Vector2 travel = new Vector2(110f, -55f);
    public float seconds = 1f;

    bool flying;

    void OnEnable()
    {
        flying = false;
        StartCoroutine(Repeat());
    }

    IEnumerator Repeat()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
            yield return Fly();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        StartCoroutine(Fly());
    }

    IEnumerator Fly()
    {
        if (flying) yield break;
        flying = true;
        var start = new Vector2(Random.Range(300, 420), -Random.Range(6, 40)); // 로고와 달 사이의 하늘
        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            float t = time / seconds;
            Vector2 position = start + travel * t;
            streak.rectTransform.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            streak.color = new Color(1f, 1f, 1f, Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        streak.color = Color.clear;
        flying = false;
    }
}
