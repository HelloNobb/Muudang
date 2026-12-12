using UnityEngine;

// CanvasScaler가 계산한 배율을 상쇄해 640×360 무대 전체를 정수 배율로 맞춘다.
// ScreenSpaceCamera에서도 홀수 해상도 여백으로 인한 반픽셀 어긋남을 보정한다.
public class PixelStage : MonoBehaviour
{
    Canvas canvas;
    RectTransform rect;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        rect = (RectTransform)transform;
    }

    void LateUpdate()
    {
        if (canvas == null || canvas.scaleFactor <= 0f) return;
        var size = canvas.pixelRect.size;
        float scale = Mathf.Max(1, Mathf.Floor(Mathf.Min(size.x / 640f, size.y / 360f)));
        transform.localScale = Vector3.one * (scale / canvas.scaleFactor);

        if (rect != null)
        {
            int remX = Mathf.RoundToInt(size.x) - Mathf.RoundToInt(640f * scale);
            int remY = Mathf.RoundToInt(size.y) - Mathf.RoundToInt(360f * scale);
            float snapX = (remX & 1) != 0 ? 0.5f / canvas.scaleFactor : 0f;
            float snapY = (remY & 1) != 0 ? 0.5f / canvas.scaleFactor : 0f;
            rect.anchoredPosition = new Vector2(snapX, snapY);
        }
    }
}
