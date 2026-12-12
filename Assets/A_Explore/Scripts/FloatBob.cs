using UnityEngine;

// 위아래로 천천히 오르내리는 움직임(유령 둥실, 사람 숨쉬기·어깨 들썩). 픽셀 단위로 끊어 움직인다.
// 다른 코드가 위치를 옮겨도 덮어쓰지 않도록 이번 프레임에 바뀐 만큼만 더한다.
public class FloatBob : MonoBehaviour
{
    [SerializeField] float amplitude = 3f; // 기준 픽셀
    [SerializeField] float period = 2f;    // 한 번 오르내리는 시간(초)

    RectTransform rect;
    float phase;         // 여럿이 똑같이 움직이지 않게 시작 시점을 흩뜨린다
    float appliedOffset;

    // RectTransform을 캐싱하고 시작 시점을 무작위로 정한다.
    void Awake()
    {
        rect = (RectTransform)transform;
        phase = Random.value * period;
    }

    // 사인 곡선 높이를 정수 픽셀로 반올림해 지난 프레임과의 차이만 적용한다.
    void Update()
    {
        float offset = Mathf.Round(Mathf.Sin((Time.time + phase) * 2f * Mathf.PI / period) * amplitude);
        rect.anchoredPosition += new Vector2(0f, offset - appliedOffset);
        appliedOffset = offset;
    }
}
