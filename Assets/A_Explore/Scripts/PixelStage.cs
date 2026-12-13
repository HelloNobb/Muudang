using UnityEngine;

// CanvasScaler의 배율을 상쇄하고 640×360 무대를 화면 중앙에 맞춘다.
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
        if (size.x <= 0f || size.y <= 0f) return;
        float fit = Mathf.Min(size.x / 640f, size.y / 360f);
        // 전체화면에서는 배율을 내림하면 네 변에 여백이 생긴다.
        // 창 모드와 에디터 미리보기에서는 기존 정수 배율을 유지한다.
        float scale = !Application.isEditor && Screen.fullScreen
            ? fit
            : Mathf.Max(1f, Mathf.Floor(fit));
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
