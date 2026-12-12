using UnityEngine;
using UnityEngine.UI;

// 탐색 장소(창문 빛줄기·수증기·먼지)와 동네 지도(가로등 발광·벚꽃 잎·개울 반짝임)에
// 환경 연출을 더한다. URP Bloom과 함께 동작해 광원 입자가 부드럽게 번진다.
public class ExploreAmbience : MonoBehaviour
{
    public enum Mood { None, Town, Hub, Steam, WarmDust, MoonDust }

    struct Particle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 pos, vel;
        public float phase, speed, baseAlpha, swayAmp;
        public Color color;
        public bool pulseOnly;
        public bool scalePulse;
        public Vector2 baseSize;
        public float minX, maxX, minY, maxY;
    }

    static readonly Color Gold = new Color(1.18f, 0.96f, 0.56f, 1f);        // HDR > 1.0으로 Bloom 유도
    static readonly Color WarmRay = new Color(1.05f, 0.90f, 0.68f, 1f);
    static readonly Color MoonRay = new Color(0.76f, 0.94f, 1.15f, 1f);
    static readonly Color Cream = new Color32(255, 246, 230, 255);
    static readonly Color Teal = new Color(0.72f, 1.12f, 1.12f, 1f);
    static readonly Color TealBright = new Color(0.92f, 1.15f, 1.12f, 1f);
    static readonly Color PetalPink = new Color32(255, 183, 207, 255);
    static readonly Color PetalLight = new Color32(255, 222, 232, 255);

    // 새 파스텔 마을(town.png)의 가로등·가게 등불 좌표(640×360 중심 기준)
    static readonly Vector2[] TownLamps =
    {
        new(-245, 141), // 왼쪽 위 집 마당 가로등
        new(-54, 76),   // 가운데 다리 가로등
        new(23, -33),   // 개울가 가로등
        new(268, 59),   // 오른쪽 회사 테라스 가로등
        new(-262, -107), // 왼쪽 아래 상점 등불
        new(-199, -78),  // 왼쪽 아래 상점 처마등
        new(72, 118),    // 위쪽 상점 등불 1
        new(127, 118),   // 위쪽 상점 등불 2
        new(213, 100),   // 오른쪽 위 빵집 창문
        new(260, -105),  // 오른쪽 아래 카페 창문
    };

    // 개울물 반짝임 좌표
    static readonly Vector2[] CreekSparkles =
    {
        new(-35, 62), new(42, 18), new(12, -48), new(-125, -108), new(-160, -148)
    };

    // 새 점집 대기실(room.png)의 실내 종이등 2개 + 마당 석등 2개 좌표(640×360 중심 기준)
    static readonly Vector2[] HubLamps =
    {
        new(-89, 96),   // 실내 왼쪽 종이등
        new(91, 95),    // 실내 오른쪽 종이등
        new(-167, -60), // 마당 왼쪽 석등
        new(172, -61),  // 마당 오른쪽 석등
    };

    [SerializeField] Sprite lanternGlowSprite;
    [SerializeField] Sprite godRaySprite;

    const int PoolSize = 72;
    Particle[] pool;
    int activeCount;

    public static ExploreAmbience Attach(Transform parent, int siblingIndex, Sprite lanternGlow = null, Sprite godRay = null)
    {
        var go = new GameObject("Ambience", typeof(RectTransform), typeof(ExploreAmbience));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.SetSiblingIndex(siblingIndex);
        var amb = go.GetComponent<ExploreAmbience>();
        amb.lanternGlowSprite = lanternGlow;
        amb.godRaySprite = godRay;
        return amb;
    }

    public void SetSprites(Sprite lanternGlow, Sprite godRay)
    {
        lanternGlowSprite = lanternGlow;
        godRaySprite = godRay;
    }

    public static Mood MoodForRoom(string roomId) => roomId switch
    {
        "car" => Mood.None,
        "bath" or "laundry" => Mood.Steam,
        "office" or "copyroom" => Mood.MoonDust,
        "home" or "bedroom" => Mood.WarmDust,
        _ => Mood.WarmDust,
    };

    void EnsurePool()
    {
        if (pool != null) return;
        pool = new Particle[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var go = new GameObject($"P{i}", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            go.SetActive(false);
            pool[i] = new Particle { rect = rect, image = img };
        }
    }

    public void SetMood(Mood mood)
    {
        EnsurePool();
        activeCount = 0;
        for (int i = 0; i < pool.Length; i++) pool[i].rect.gameObject.SetActive(false);

        switch (mood)
        {
            case Mood.Town: SetupTown(); break;
            case Mood.Hub: SetupHub(); break;
            case Mood.Steam: SetupSteam(); break;
            case Mood.WarmDust: SetupDust(warm: true); break;
            case Mood.MoonDust: SetupDust(warm: false); break;
        }
    }

    void SetupTown()
    {
        // 가로등·가게 등불에 부드러운 황금빛 후광(URP Bloom 연동)
        for (int i = 0; i < TownLamps.Length && activeCount < PoolSize; i++)
        {
            bool streetLamp = i < 4;
            float sz = streetLamp ? 38f : 28f;
            Spawn(TownLamps[i], Vector2.zero, new Vector2(sz, sz),
                Gold, streetLamp ? 0.42f : 0.30f,
                speed: Random.Range(1.2f, 2.0f), pulseOnly: true,
                sprite: lanternGlowSprite, scalePulse: true);
        }
        // 개울물 윤슬 반짝임
        for (int i = 0; i < CreekSparkles.Length && activeCount < PoolSize; i++)
        {
            Spawn(CreekSparkles[i], Vector2.zero, new Vector2(7, 2),
                TealBright, 0.52f, speed: Random.Range(2.2f, 3.6f), pulseOnly: true);
        }
        // 바람에 흩날리는 벚꽃 잎
        for (int i = 0; i < 20 && activeCount < PoolSize; i++)
        {
            bool large = i % 3 == 0;
            Spawn(new Vector2(Random.Range(-315f, 315f), Random.Range(-170f, 175f)),
                new Vector2(Random.Range(12f, 24f), -Random.Range(10f, 20f)),
                large ? new Vector2(3, 2) : new Vector2(2, 2),
                large ? PetalPink : PetalLight,
                large ? 0.85f : 0.70f,
                speed: Random.Range(1.5f, 2.8f), pulseOnly: false,
                swayAmp: Random.Range(10f, 18f),
                minX: -325f, maxX: 325f, minY: -185f, maxY: 185f);
        }
        // 밤 공기 속 은은한 영기 반딧불
        for (int i = 0; i < 10 && activeCount < PoolSize; i++)
        {
            bool spirit = i % 2 == 0;
            Spawn(new Vector2(Random.Range(-290f, 290f), Random.Range(-140f, 140f)),
                new Vector2(Random.Range(-6f, 6f), Random.Range(5f, 12f)),
                spirit ? new Vector2(8, 8) : new Vector2(6, 6),
                spirit ? Teal : Gold,
                0.55f, speed: Random.Range(1.8f, 3.0f), pulseOnly: false,
                sprite: lanternGlowSprite, swayAmp: 8f);
        }
    }

    void SetupHub()
    {
        // 실내 종이등 2개 + 마당 석등 2개 은은한 호흡 불빛
        for (int i = 0; i < HubLamps.Length && activeCount < PoolSize; i++)
        {
            bool stone = i >= 2;
            float sz = stone ? 42f : 34f;
            Spawn(HubLamps[i], Vector2.zero, new Vector2(sz, sz),
                Gold, stone ? 0.40f : 0.32f,
                speed: Random.Range(1.1f, 1.8f), pulseOnly: true,
                sprite: lanternGlowSprite, scalePulse: true);
        }
        // 마당 벚꽃나무 주변 흩날리는 벚꽃 잎 (좌우 마당 중심)
        for (int i = 0; i < 10 && activeCount < PoolSize; i++)
        {
            bool leftYard = i < 6;
            float minX = leftYard ? -315f : 145f;
            float maxX = leftYard ? -145f : 315f;
            bool large = i % 3 == 0;
            Spawn(new Vector2(Random.Range(minX, maxX), Random.Range(-115f, 155f)),
                new Vector2(Random.Range(8f, 16f), -Random.Range(8f, 15f)),
                large ? new Vector2(3, 2) : new Vector2(2, 2),
                large ? PetalPink : PetalLight,
                large ? 0.80f : 0.65f,
                speed: Random.Range(1.4f, 2.4f), pulseOnly: false,
                swayAmp: Random.Range(8f, 14f),
                minX: minX, maxX: maxX, minY: -120f, maxY: 165f);
        }
        // 좌우 밤 마당을 천천히 떠도는 반딧불
        for (int i = 0; i < 8 && activeCount < PoolSize; i++)
        {
            bool leftYard = i % 2 == 0;
            float minX = leftYard ? -305f : 155f;
            float maxX = leftYard ? -155f : 305f;
            bool teal = i % 3 == 0;
            Spawn(new Vector2(Random.Range(minX, maxX), Random.Range(-105f, 115f)),
                new Vector2(Random.Range(-4f, 4f), Random.Range(3f, 8f)),
                teal ? new Vector2(7, 7) : new Vector2(6, 6),
                teal ? Teal : Gold,
                0.52f, speed: Random.Range(1.6f, 2.8f), pulseOnly: false,
                sprite: lanternGlowSprite, swayAmp: 7f,
                minX: minX, maxX: maxX, minY: -115f, maxY: 130f);
        }
    }

    void SetupSteam()
    {
        // 부드럽게 피어오르는 큰 수증기 뭉게
        for (int i = 0; i < 14 && activeCount < PoolSize; i++)
        {
            float w = Random.Range(34f, 56f);
            float h = Random.Range(22f, 36f);
            Spawn(new Vector2(Random.Range(-280f, 280f), Random.Range(-140f, 130f)),
                new Vector2(Random.Range(-4f, 4f), Random.Range(10f, 20f)),
                new Vector2(w, h),
                i % 2 == 0 ? Cream : TealBright,
                0.22f, speed: Random.Range(0.9f, 1.7f), pulseOnly: false,
                sprite: lanternGlowSprite, swayAmp: 12f);
        }
        // 반짝이는 미세 물방울
        for (int i = 0; i < 18 && activeCount < PoolSize; i++)
        {
            Spawn(new Vector2(Random.Range(-290f, 290f), Random.Range(-140f, 140f)),
                new Vector2(Random.Range(-5f, 5f), Random.Range(12f, 24f)),
                i % 2 == 0 ? new Vector2(2, 2) : new Vector2(3, 2),
                TealBright, 0.42f, speed: Random.Range(1.4f, 2.5f), pulseOnly: false, swayAmp: 7f);
        }
    }

    void SetupDust(bool warm)
    {
        // 창문에서 사선으로 쏟아지는 빛줄기(God Ray)
        Color rayColor = warm ? WarmRay : MoonRay;
        float rayAlpha = warm ? 0.16f : 0.20f;
        Vector2[] rayPositions = warm
            ? new Vector2[] { new(-150, 75), new(125, 82) }
            : new Vector2[] { new(-165, 84), new(25, 78), new(190, 82) };
        for (int i = 0; i < rayPositions.Length && activeCount < PoolSize; i++)
        {
            Spawn(rayPositions[i], Vector2.zero, new Vector2(130f, 240f),
                rayColor, rayAlpha, speed: Random.Range(0.55f, 0.9f), pulseOnly: true,
                sprite: godRaySprite, angle: -24f);
        }

        // 빛줄기 속 떠다니는 먼지·영기 입자
        for (int i = 0; i < 28 && activeCount < PoolSize; i++)
        {
            bool glowing = i % 4 == 0;
            Color col = glowing ? (warm ? Gold : Teal) : (warm ? Cream : TealBright);
            Spawn(new Vector2(Random.Range(-305f, 305f), Random.Range(-145f, 145f)),
                new Vector2(Random.Range(-7f, 7f), Random.Range(3f, 10f)),
                glowing ? new Vector2(7, 7) : (i % 2 == 0 ? new Vector2(2, 2) : new Vector2(1, 1)),
                col, glowing ? 0.50f : 0.42f,
                speed: Random.Range(1.1f, 2.4f), pulseOnly: false,
                sprite: glowing ? lanternGlowSprite : null, swayAmp: 8f);
        }
    }

    void Spawn(Vector2 pos, Vector2 vel, Vector2 size, Color color, float alpha, float speed, bool pulseOnly,
        Sprite sprite = null, float angle = 0f, bool scalePulse = false, float swayAmp = 6f,
        float minX = -315f, float maxX = 315f, float minY = -160f, float maxY = 160f)
    {
        ref var p = ref pool[activeCount++];
        p.pos = pos;
        p.vel = vel;
        p.color = color;
        p.baseAlpha = alpha;
        p.speed = speed;
        p.phase = Random.value * Mathf.PI * 2f;
        p.pulseOnly = pulseOnly;
        p.scalePulse = scalePulse;
        p.swayAmp = swayAmp;
        p.baseSize = size;
        p.minX = minX; p.maxX = maxX; p.minY = minY; p.maxY = maxY;
        p.image.sprite = sprite;
        p.rect.sizeDelta = size;
        p.rect.localScale = Vector3.one;
        p.rect.anchoredPosition = new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y));
        p.rect.localRotation = angle != 0f ? Quaternion.Euler(0, 0, angle) : Quaternion.identity;
        p.image.color = new Color(color.r, color.g, color.b, alpha);
        p.rect.gameObject.SetActive(true);
    }

    void Update()
    {
        if (pool == null || activeCount == 0) return;
        float dt = Time.deltaTime;
        float t = Time.time;

        for (int i = 0; i < activeCount; i++)
        {
            ref var p = ref pool[i];
            if (!p.pulseOnly)
            {
                float drift = Mathf.Sin(t * 1.1f + p.phase) * p.swayAmp;
                p.pos.x += (p.vel.x + drift) * dt;
                p.pos.y += p.vel.y * dt;

                if (p.pos.y < p.minY) { p.pos.y = p.maxY; p.pos.x = Random.Range(p.minX, p.maxX); }
                else if (p.pos.y > p.maxY) { p.pos.y = p.minY; p.pos.x = Random.Range(p.minX, p.maxX); }
                if (p.pos.x < p.minX) p.pos.x = p.maxX;
                else if (p.pos.x > p.maxX) p.pos.x = p.minX;

                p.rect.anchoredPosition = new Vector2(Mathf.Round(p.pos.x), Mathf.Round(p.pos.y));
            }

            if (p.speed > 0f)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(t * p.speed + p.phase);
                float pulse = 0.42f + 0.58f * wave;
                p.image.color = new Color(p.color.r, p.color.g, p.color.b, p.baseAlpha * pulse);
                if (p.scalePulse)
                    p.rect.localScale = Vector3.one * (0.90f + 0.22f * wave);
            }
        }
    }
}
