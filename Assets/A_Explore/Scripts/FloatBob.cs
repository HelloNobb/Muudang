using UnityEngine;

// 위아래로 천천히 오르내리는 움직임(유령 둥실, 사람 숨쉬기·어깨 들썩). 픽셀 단위로 끊어 움직인다.
// 다른 코드가 위치를 옮겨도 덮어쓰지 않도록 이번 프레임에 바뀐 만큼만 더한다.
public class FloatBob : MonoBehaviour
{
    [SerializeField] float amplitude = 3f; // 기준 픽셀
    [SerializeField] float period = 2f;    // 한 번 오르내리는 시간(초)
    [SerializeField] bool stepped;         // 켜면 사인 대신 기준·아래 두 프레임으로 끊는다(2등신 픽셀 캐릭터 숨쉬기)

    RectTransform rect;
    float phase;         // 여럿이 똑같이 움직이지 않게 시작 시점을 흩뜨린다
    float appliedOffset;

    // RectTransform을 캐싱하고 시작 시점을 무작위로 정한다.
    void Awake()
    {
        rect = (RectTransform)transform;
        phase = Random.value * period;
    }

    // 이번 높이(사인 또는 두 프레임)를 정수 픽셀로 구해 지난 프레임과의 차이만 적용한다.
    void Update()
    {
        float cycle = (Time.time + phase) / period;
        float offset = stepped
            ? (cycle % 1f < 0.5f ? 0f : -Mathf.Round(amplitude))
            : Mathf.Round(Mathf.Sin(cycle * 2f * Mathf.PI) * amplitude);
        rect.anchoredPosition += new Vector2(0f, offset - appliedOffset);
        appliedOffset = offset;
    }
}
