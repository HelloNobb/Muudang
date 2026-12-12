using UnityEngine;

// UI 그림을 위아래로 둥실거리게 한다. 픽셀이 어긋나지 않게 1픽셀 단위로만 움직인다.
public class Bobbing : MonoBehaviour
{
    public float amplitude = 4f;
    public float periodSeconds = 2.4f;

    RectTransform rect;
    Vector2 home;

    void Start()
    {
        rect = (RectTransform)transform;
        home = rect.anchoredPosition;
    }

    void Update()
    {
        float y = Mathf.Sin(Time.time * 2f * Mathf.PI / periodSeconds) * amplitude;
        rect.anchoredPosition = home + Vector2.up * Mathf.Round(y);
    }
}
