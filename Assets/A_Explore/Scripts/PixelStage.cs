using UnityEngine;

// CanvasScaler가 계산한 배율을 상쇄해 640×360 무대 전체를 정수 배율로 맞춘다.
public class PixelStage : MonoBehaviour
{
    Canvas canvas;

    void Awake() => canvas = GetComponentInParent<Canvas>();

    void LateUpdate()
    {
        if (canvas == null || canvas.scaleFactor <= 0f) return;
        var size = canvas.pixelRect.size;
        float scale = Mathf.Max(1, Mathf.Floor(Mathf.Min(size.x / 640, size.y / 360)));
        transform.localScale = Vector3.one * (scale / canvas.scaleFactor);
    }
}
