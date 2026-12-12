using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 점집 문 앞에서 줄 서 있는 손님들의 개성 있는 대기(Idle) 애니메이션과 소품 파티클(담배 연기·발 먼지·안경 반짝임)을 재생한다.
public class WaitingCustomer : MonoBehaviour
{
    public enum Persona { Client, Uncle, Ajumma }

    struct MiniParticle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 pos, vel;
        public float age, life, baseAlpha, swayAmp, phase;
        public Color color;
    }

    static readonly Color SmokeLight = new Color32(255, 246, 230, 255);
    static readonly Color SmokeCool = new Color32(214, 243, 239, 255);
    static readonly Color DustWarm = new Color32(226, 197, 149, 255);
    static readonly Color SparkleWhite = new Color(1.2f, 1.2f, 1.15f, 1f);

    Image body;
    Persona persona;
    readonly Dictionary<string, Sprite> sprites = new();
    Coroutine routine;
    bool paused;

    const int PoolSize = 8;
    MiniParticle[] pool;
    int poolCursor;

    public void Setup(Persona kind, Sprite[] allFrames, Sprite shadowSprite, int slotIndex)
    {
        body = GetComponent<Image>();
        persona = kind;
        sprites.Clear();
        if (allFrames != null)
        {
            foreach (var s in allFrames)
                if (s != null) sprites[s.name] = s;
        }

        // 발밑 고정 그림자 (Customer 이름이 붙지 않아 HubSmokeTest 집계에 영향 없음)
        if (shadowSprite != null && transform.Find("GroundShadow") == null)
        {
            var shGo = new GameObject("GroundShadow", typeof(RectTransform), typeof(Image));
            var shRect = (RectTransform)shGo.transform;
            shRect.SetParent(transform, false);
            shRect.anchorMin = shRect.anchorMax = new Vector2(0.5f, 0f);
            shRect.pivot = new Vector2(0.5f, 0.5f);
            shRect.sizeDelta = new Vector2(20f, 5f);
            shRect.anchoredPosition = new Vector2(0f, 1f);
            var shImg = shGo.GetComponent<Image>();
            shImg.sprite = shadowSprite;
            shImg.color = new Color(1f, 1f, 1f, 0.32f);
            shImg.raycastTarget = false;
            shRect.SetAsFirstSibling();
        }

        EnsureParticles();
        SetPose(DefaultIdleName());
        if (body != null && body.sprite != null) body.SetNativeSize();

        // 손님마다 시작 박자를 흩어 놓아 로봇처럼 같이 움직이지 않게 한다.
        float stagger = 0.25f + slotIndex * 0.45f + Random.Range(0f, 0.55f);
        routine = StartCoroutine(RunIdleLoop(stagger));
    }

    void EnsureParticles()
    {
        if (pool != null) return;
        pool = new MiniParticle[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var go = new GameObject($"Fx{i}", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            go.SetActive(false);
            pool[i] = new MiniParticle { rect = rect, image = img };
        }
    }

    string DefaultIdleName() => persona switch
    {
        Persona.Uncle => "uncle_idle",
        Persona.Ajumma => "ajumma_idle",
        _ => "client_idle",
    };

    string BlinkName() => persona switch
    {
        Persona.Uncle => "uncle_blink",
        Persona.Ajumma => "ajumma_blink",
        _ => "client_blink",
    };

    void SetPose(string key)
    {
        if (body != null && sprites.TryGetValue(key, out Sprite s))
            body.sprite = s;
    }

    // 앞 손님이 입장 걷기를 시작할 때 대기 루프를 깔끔히 멈춘다.
    public void StopIdle()
    {
        paused = true;
        if (routine != null) StopCoroutine(routine);
        routine = null;
        SetPose(DefaultIdleName());
    }

    // 문이 열릴 때 뒷손님들이 담배·부채를 접고 문 쪽을 힐끗 바라본다.
    public void ReactToDoorOpen()
    {
        paused = true;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(GlanceTowardDoor());
    }

    IEnumerator GlanceTowardDoor()
    {
        SetPose(persona == Persona.Uncle ? "uncle_look_l" : persona == Persona.Ajumma ? "ajumma_look_l" : "client_look_l");
        yield return new WaitForSeconds(0.45f);
        if (persona == Persona.Uncle) SetPose("uncle_back");
        else if (persona == Persona.Ajumma) SetPose("ajumma_back");
    }

    IEnumerator RunIdleLoop(float initialDelay)
    {
        yield return WaitWithBlinks(initialDelay);
        int lastAction = -1;
        while (!paused)
        {
            int count = persona == Persona.Client ? 3 : 5;
            int action = Random.Range(0, count);
            if (action == lastAction) action = (action + 1) % count;
            lastAction = action;

            switch (persona)
            {
                case Persona.Uncle:
                    if (action == 0) yield return UncleSmoke();
                    else if (action == 1) yield return UncleFootTap();
                    else if (action == 2) yield return LookAndPeek("uncle_look_l", "uncle_look_r", "uncle_back");
                    else if (action == 3) yield return UncleSmoke(); // 담배·발 탁탁 비중을 높여 개성 강조
                    else yield return BriefEmote("uncle_happy", 0.95f);
                    break;

                case Persona.Ajumma:
                    if (action == 0) yield return AjummaCrossArms();
                    else if (action == 1) yield return AjummaFan();
                    else if (action == 2) yield return AjummaGlasses();
                    else if (action == 3) yield return LookAndPeek("ajumma_look_l", "ajumma_look_r", "ajumma_back");
                    else yield return BriefEmote("ajumma_happy", 0.95f);
                    break;

                default:
                    if (action == 0) yield return ClientPhone();
                    else if (action == 1) yield return LookAndPeek("client_look_l", "client_look_r", null);
                    else yield return ClientPhone();
                    break;
            }

            SetPose(DefaultIdleName());
            yield return WaitWithBlinks(Random.Range(0.9f, 2.0f));
        }
    }

    IEnumerator WaitWithBlinks(float seconds)
    {
        float remaining = seconds;
        while (remaining > 0f && !paused)
        {
            float wait = Mathf.Min(remaining, Random.Range(1.4f, 2.6f));
            yield return new WaitForSeconds(wait);
            remaining -= wait;
            if (remaining > 0.2f && !paused)
            {
                SetPose(BlinkName());
                yield return new WaitForSeconds(0.12f);
                SetPose(DefaultIdleName());
                remaining -= 0.12f;
            }
        }
    }

    // 아저씨: 담배 들기 → 한 모금 빨기 → 연기 후~ 내뱉기 (올라가는 픽셀 연기 파티클)
    IEnumerator UncleSmoke()
    {
        SetPose("uncle_smoke_hold");
        SpawnParticle(new Vector2(11f, -12f), new Vector2(3f, 12f), new Vector2(2f, 2f), SmokeCool, 0.55f, 0.9f, 4f);
        yield return new WaitForSeconds(0.65f);

        SetPose("uncle_smoke_puff");
        yield return new WaitForSeconds(0.35f);
        SpawnParticle(new Vector2(6f, -3f), new Vector2(4f, 14f), new Vector2(2f, 2f), SmokeLight, 0.65f, 1.0f, 5f);
        yield return new WaitForSeconds(0.45f);

        SetPose("uncle_smoke_exhale");
        for (int i = 0; i < 4; i++)
        {
            SpawnParticle(new Vector2(1f + i * 0.8f, -4f), new Vector2(Random.Range(4f, 9f), Random.Range(13f, 18f)),
                i % 2 == 0 ? new Vector2(3f, 2f) : new Vector2(2f, 2f),
                i % 2 == 0 ? SmokeLight : SmokeCool, 0.72f, Random.Range(1.0f, 1.4f), 6f);
            yield return new WaitForSeconds(0.14f);
        }
        yield return new WaitForSeconds(0.45f);

        SetPose("uncle_smoke_hold");
        SpawnParticle(new Vector2(11f, -12f), new Vector2(2f, 11f), new Vector2(2f, 2f), SmokeCool, 0.50f, 0.85f, 4f);
        yield return new WaitForSeconds(0.55f);
    }

    // 아저씨: 지루해서 발 탁탁거리기 (먼지 티끌 연출 포함)
    IEnumerator UncleFootTap()
    {
        int taps = Random.Range(4, 7);
        for (int i = 0; i < taps; i++)
        {
            SetPose("uncle_tap_up");
            yield return new WaitForSeconds(0.15f);
            SetPose("uncle_tap_down");
            SpawnParticle(new Vector2(6f, -22f), new Vector2(Random.Range(8f, 14f), Random.Range(3f, 6f)),
                new Vector2(2f, 1f), DustWarm, 0.65f, 0.28f, 0f);
            yield return new WaitForSeconds(0.18f);
        }
        yield return new WaitForSeconds(0.3f);
    }

    // 아줌마: 팔짱 끼고 기다리기 (중간에 발 톡톡 또는 못마땅한 표정 섞임)
    IEnumerator AjummaCrossArms()
    {
        SetPose("ajumma_cross");
        yield return new WaitForSeconds(Random.Range(1.0f, 1.6f));

        if (Random.value < 0.55f)
        {
            int taps = Random.Range(3, 5);
            for (int i = 0; i < taps; i++)
            {
                SetPose("ajumma_cross_tap");
                yield return new WaitForSeconds(0.16f);
                SetPose("ajumma_cross");
                SpawnParticle(new Vector2(-5f, -22f), new Vector2(Random.Range(-12f, -6f), Random.Range(3f, 6f)),
                    new Vector2(2f, 1f), DustWarm, 0.6f, 0.26f, 0f);
                yield return new WaitForSeconds(0.20f);
            }
        }
        else
        {
            SetPose("ajumma_cross_annoyed");
            SpawnParticle(new Vector2(-2f, -4f), new Vector2(-5f, 6f), new Vector2(3f, 2f), SmokeCool, 0.55f, 0.7f, 3f);
            yield return new WaitForSeconds(1.1f);
            SetPose("ajumma_cross");
        }
        yield return new WaitForSeconds(0.75f);
    }

    // 아줌마: 안경 추켜올리기 + 안경알 하얀 반짝임
    IEnumerator AjummaGlasses()
    {
        SetPose("ajumma_glasses");
        SpawnParticle(new Vector2(-4f, 0f), Vector2.zero, new Vector2(3f, 3f), SparkleWhite, 0.95f, 0.32f, 0f);
        yield return new WaitForSeconds(0.68f);
    }

    // 아줌마: 벚꽃 부채 살랑살랑 부채질
    IEnumerator AjummaFan()
    {
        int waves = Random.Range(5, 8);
        for (int i = 0; i < waves; i++)
        {
            SetPose(i % 2 == 0 ? "ajumma_fan_1" : "ajumma_fan_2");
            yield return new WaitForSeconds(0.21f);
        }
    }

    // 의뢰인 1호: 초조하게 스마트폰 확인
    IEnumerator ClientPhone()
    {
        SetPose("client_phone");
        yield return new WaitForSeconds(Random.Range(1.6f, 2.5f));
    }

    // 좌우 두리번 + 문 쪽 힐끗 뒤돌아보기
    IEnumerator LookAndPeek(string lookL, string lookR, string back)
    {
        SetPose(lookL);
        yield return new WaitForSeconds(0.62f);
        if (!string.IsNullOrEmpty(back) && Random.value < 0.65f)
        {
            SetPose(back);
            yield return new WaitForSeconds(Random.Range(1.0f, 1.5f));
        }
        SetPose(lookR);
        yield return new WaitForSeconds(0.58f);
    }

    IEnumerator BriefEmote(string pose, float duration)
    {
        SetPose(pose);
        yield return new WaitForSeconds(duration);
    }

    void SpawnParticle(Vector2 pos, Vector2 vel, Vector2 size, Color col, float alpha, float life, float sway)
    {
        if (pool == null) return;
        ref var p = ref pool[poolCursor];
        poolCursor = (poolCursor + 1) % pool.Length;
        p.pos = pos;
        p.vel = vel;
        p.color = col;
        p.baseAlpha = alpha;
        p.life = life;
        p.age = 0f;
        p.swayAmp = sway;
        p.phase = Random.value * Mathf.PI * 2f;
        p.rect.sizeDelta = size;
        p.rect.anchoredPosition = new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y));
        p.image.color = new Color(col.r, col.g, col.b, alpha);
        p.rect.gameObject.SetActive(true);
    }

    void Update()
    {
        if (pool == null) return;
        float dt = Time.deltaTime;
        float t = Time.time;
        for (int i = 0; i < pool.Length; i++)
        {
            ref var p = ref pool[i];
            if (!p.rect.gameObject.activeSelf) continue;
            p.age += dt;
            if (p.age >= p.life)
            {
                p.rect.gameObject.SetActive(false);
                continue;
            }
            float progress = p.age / p.life;
            float drift = p.swayAmp > 0f ? Mathf.Sin(t * 4.5f + p.phase) * p.swayAmp : 0f;
            p.pos.x += (p.vel.x + drift) * dt;
            p.pos.y += p.vel.y * dt;
            p.rect.anchoredPosition = new Vector2(Mathf.Round(p.pos.x), Mathf.Round(p.pos.y));
            p.image.color = new Color(p.color.r, p.color.g, p.color.b, p.baseAlpha * (1f - progress));
        }
    }
}
