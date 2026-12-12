using UnityEngine;

// 위아래로 천천히 떠 있는 움직임. 픽셀 단위로 끊어 움직여 픽셀이 뭉개지지 않는다.
public class FloatBob : MonoBehaviour
{
    [SerializeField] float amplitude = 3f; // 기준 픽셀
    [SerializeField] float period = 2f;    // 한 번 오르내리는 시간(초)

    RectTransform rect;
    Vector2 origin;

    // 시작 위치를 기억한다.
    void Awake()
    {
        rect = (RectTransform)transform;
        origin = rect.anchoredPosition;
    }

    // 사인 곡선 높이를 정수 픽셀로 반올림해 적용한다.
    void Update()
    {
        float offset = Mathf.Round(Mathf.Sin(Time.time * 2f * Mathf.PI / period) * amplitude);
        rect.anchoredPosition = origin + new Vector2(0f, offset);
    }
}
