using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 포켓몬 카드처럼 그림·제목·설명을 담고 홀로그램 빛이 도는 장면 카드. 탐색의 기억 보기와 점괘 상세 보기가 같이 쓴다.
public class HoloCard : MonoBehaviour
{
    [SerializeField] RectTransform body;      // 돌리고 키우는 카드 몸체
    [SerializeField] GameObject front;
    [SerializeField] GameObject back;
    [SerializeField] Image picture;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text description;
    [SerializeField] Graphic[] foils;         // 홀로 재질(Jam/HoloFoil)을 쓰는 그래픽
    [SerializeField] Image flash;             // 짠 하고 나타날 때 번쩍이는 흰 판
    [SerializeField] Color emptyPictureColor = new Color32(121, 102, 128, 255);

    [Header("연출")]
    [SerializeField] float spinSeconds = 1.2f;
    [SerializeField] float spinTurns = 4f;
    [SerializeField] float startScale = 0.35f;
    [SerializeField] float popSeconds = 0.22f;
    [SerializeField] float popScale = 0.12f;   // 짠 할 때 커졌다 돌아오는 비율
    [SerializeField] float swayDegrees = 14f;  // 나타난 뒤 좌우로 기울어 홀로 빛을 흘리는 각도
    [SerializeField] float swaySpeed = 1.4f;

    static readonly int TiltId = Shader.PropertyToID("_Tilt");

    Material foilMaterial;
    float spinElapsed;
    float popElapsed;
    float swayTime;

    // 홀로 재질을 카드마다 복사해 기울기를 따로 넣는다.
    void Awake()
    {
        if (foils.Length == 0 || foils[0].material == null) return;
        foilMaterial = new Material(foils[0].material);
        foreach (Graphic foil in foils) foil.material = foilMaterial;
    }

    // 카드 내용을 채우고 켠다. reveal이면 핑글핑글 돌다가 짠 하고 나타나고, 아니면 바로 보인다.
    public void Show(SceneCardData card, Sprite image, bool reveal)
    {
        title.text = card.title;
        description.text = card.description;
        picture.sprite = image;
        picture.color = image != null ? Color.white : emptyPictureColor;
        if (image != null) picture.SetNativeSize();

        spinElapsed = reveal ? 0f : spinSeconds;
        popElapsed = reveal ? 0f : popSeconds;
        swayTime = 0f;
        flash.color = Color.clear;
        gameObject.SetActive(true);
        Animate(0f);
    }

    void Update() => Animate(Time.unscaledDeltaTime);

    // 회전(감속하며 정면에 멈춤) → 짠(크기 튐·번쩍) → 좌우 흔들림 순서로 카드 몸체를 움직인다.
    void Animate(float deltaTime)
    {
        float angle;
        float scale = 1f;
        if (spinElapsed < spinSeconds)
        {
            spinElapsed += deltaTime;
            float t = Mathf.Clamp01(spinElapsed / spinSeconds);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            angle = (1f - eased) * spinTurns * 360f;
            scale = Mathf.Lerp(startScale, 1f, eased);
        }
        else
        {
            if (popElapsed < popSeconds)
            {
                popElapsed += deltaTime;
                float t = Mathf.Clamp01(popElapsed / popSeconds);
                scale = 1f + popScale * Mathf.Sin(t * Mathf.PI);
                flash.color = new Color(1f, 1f, 1f, 0.85f * (1f - t));
            }
            swayTime += deltaTime;
            angle = Mathf.Sin(swayTime * swaySpeed) * swayDegrees;
        }

        body.localEulerAngles = new Vector3(0f, angle, 0f);
        body.localScale = Vector3.one * scale;
        bool facing = Mathf.Cos(angle * Mathf.Deg2Rad) >= 0f;
        if (front.activeSelf != facing) front.SetActive(facing);
        if (back.activeSelf == facing) back.SetActive(!facing);
        if (foilMaterial != null) foilMaterial.SetFloat(TiltId, angle / 90f);
    }

    void OnDestroy()
    {
        if (foilMaterial != null) Destroy(foilMaterial);
    }
}
