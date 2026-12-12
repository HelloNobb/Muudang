using UnityEngine;

// 점집 둘레를 떠다니는 혼불. 마우스가 가까이 오면 천천히 따라온다.
public class TitleWisp : MonoBehaviour
{
    public Vector2 home; // 화면 왼쪽 아래에서 잰 픽셀
    public Vector2 drift = new Vector2(22f, 10f);
    public float followDistance = 130f;
    public float smoothSeconds = 1.4f;

    RectTransform rect;
    RectTransform area;
    Vector2 position;
    Vector2 velocity;
    float seed;

    void Awake()
    {
        rect = (RectTransform)transform;
        area = (RectTransform)transform.parent;
        position = home;
        seed = home.x; // 혼불마다 다르게 움직이게 한다.
    }

    void Update()
    {
        var sway = new Vector2(Mathf.Sin(Time.time * 0.45f + seed), Mathf.Sin(Time.time * 0.7f + seed * 2f));
        Vector2 target = home + sway * drift;
        if (TitleScreen.TryGetCursor(area, out Vector2 cursor) && Vector2.Distance(cursor, home) < followDistance)
            target = cursor + sway * 14f; // 마우스에 딱 붙지 않고 곁을 맴돈다.
        position = Vector2.SmoothDamp(position, target, ref velocity, smoothSeconds);
        rect.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
    }
}
