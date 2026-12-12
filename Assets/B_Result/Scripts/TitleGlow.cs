using UnityEngine;
using UnityEngine.UI;

// 배경에 겹친 빛 그림을 숨 쉬듯 천천히 밝혔다 어둡게 한다. 마우스를 올린 동안에는 조금 더 밝다.
[RequireComponent(typeof(Image))]
public class TitleGlow : MonoBehaviour
{
    public float low = 0.1f;
    public float high = 0.5f;
    public float period = 6f; // 한 번 밝아졌다 어두워지는 시간(초)
    public float phase;       // 0~1. 빛마다 다르게 주어 한꺼번에 깜빡이지 않게 한다.
    public float hoverBoost = 0.3f;

    public bool Hovered { get; set; }

    Image image;
    float boost;

    void Awake()
    {
        image = GetComponent<Image>();
    }

    void Update()
    {
        boost = Mathf.MoveTowards(boost, Hovered ? hoverBoost : 0f, hoverBoost * Time.deltaTime / 0.6f);
        float breath = (1f - Mathf.Cos((Time.time / period + phase) * 2f * Mathf.PI)) / 2f;
        Color color = image.color;
        color.a = Mathf.Clamp01(Mathf.Lerp(low, high, breath) + boost);
        image.color = color;
    }
}
