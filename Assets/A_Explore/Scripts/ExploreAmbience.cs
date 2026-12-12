using UnityEngine;
using UnityEngine.UI;

// 탐색 장소(비·수증기·먼지/영기)와 동네 지도(가로등 호흡·밤 반딧불)에 픽셀 단위 환경 움직임을 더한다.
public class ExploreAmbience : MonoBehaviour
{
    public enum Mood { None, Town, Rain, Steam, WarmDust, MoonDust }

    struct Particle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 pos, vel;
        public float phase, speed, baseAlpha;
        public Color color;
        public bool pulseOnly;
        public float minX, maxX, minY, maxY;
    }

    static readonly Color Gold = new Color32(255, 211, 122, 255);
    static readonly Color Cream = new Color32(255, 246, 230, 255);
    static readonly Color Teal = new Color32(159, 217, 214, 255);
    static readonly Color TealBright = new Color32(214, 243, 239, 255);
    static readonly Color Lavender = new Color32(141, 111, 150, 255);

    // town.png의 가로등·창문·강물 반사 위치(640×360 중심 기준 픽셀)
    static readonly Vector2[] TownLights =
    {
        new(-252, 95), new(-242, 4), new(-176, 20), new(-36, -6),
        new(46, 8), new(-70, 128), new(28, 118), new(162, 54),
        new(-118, -104), new(-260, -70), new(-130, -148), new(170, -135),
    };

    const int PoolSize = 42;
    Particle[] pool;
    int activeCount;
    Mood current;

    public static ExploreAmbience Attach(Transform parent, int siblingIndex)
    {
        var go = new GameObject("Ambience", typeof(RectTransform), typeof(ExploreAmbience));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.SetSiblingIndex(siblingIndex);
        return go.GetComponent<ExploreAmbience>();
    }

    public static Mood MoodForRoom(string roomId) => roomId switch
    {
        "car" => Mood.Rain,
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
        current = mood;
        activeCount = 0;
        for (int i = 0; i < pool.Length; i++) pool[i].rect.gameObject.SetActive(false);

        switch (mood)
        {
            case Mood.Town: SetupTown(); break;
            case Mood.Rain: SetupRain(); break;
            case Mood.Steam: SetupSteam(); break;
            case Mood.WarmDust: SetupDust(warm: true); break;
            case Mood.MoonDust: SetupDust(warm: false); break;
        }
    }

    void SetupTown()
    {
        // 가로등·강물 반사 호흡 불빛
        for (int i = 0; i < TownLights.Length && activeCount < PoolSize; i++)
        {
            bool water = i >= 9;
            Spawn(TownLights[i], Vector2.zero,
                water ? new Vector2(6, 2) : new Vector2(4, 4),
                water ? TealBright : Gold,
                water ? 0.34f : 0.42f,
                speed: Random.Range(1.2f, 2.2f), pulseOnly: true);
        }
        // 밤 공기 속 떠다니는 미세 혼불·반딧불
        for (int i = 0; i < 16 && activeCount < PoolSize; i++)
        {
            bool spirit = i % 3 == 0;
            Spawn(new Vector2(Random.Range(-300f, 300f), Random.Range(-150f, 145f)),
                new Vector2(Random.Range(-8f, 8f), Random.Range(4f, 11f)),
                spirit ? new Vector2(2, 2) : new Vector2(1, 1),
                spirit ? Teal : Gold,
                spirit ? 0.55f : 0.48f,
                speed: Random.Range(1.4f, 2.8f), pulseOnly: false);
        }
    }

    void SetupRain()
    {
        // 앞유리 + 양옆 빗줄기 (차 내부 시트를 방해하지 않도록 바깥/창 영역 위주)
        for (int i = 0; i < 34 && activeCount < PoolSize; i++)
        {
            float minX, maxX, minY, maxY;
            if (i < 16) { minX = -175f; maxX = 175f; minY = 92f; maxY = 176f; }       // 앞유리
            else if (i < 25) { minX = -316f; maxX = -195f; minY = -176f; maxY = 176f; } // 왼쪽 도로
            else { minX = 195f; maxX = 316f; minY = -176f; maxY = 176f; }               // 오른쪽 도로

            bool bright = i % 3 == 0;
            int len = bright ? 9 : 6;
            Spawn(new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY)),
                new Vector2(-28f, -Random.Range(150f, 220f)),
                new Vector2(1, len),
                bright ? TealBright : Lavender,
                bright ? 0.55f : 0.38f,
                speed: 0f, pulseOnly: false,
                minX: minX, maxX: maxX, minY: minY, maxY: maxY);
        }
        // 양옆 빗물 웅덩이 반짝임
        Vector2[] splashes = { new(-280, -30), new(-255, 60), new(-245, -110), new(260, 45), new(285, -65), new(245, 115) };
        for (int i = 0; i < splashes.Length && activeCount < PoolSize; i++)
            Spawn(splashes[i], Vector2.zero, new Vector2(4, 1), TealBright, 0.5f, speed: Random.Range(3.2f, 5.2f), pulseOnly: true);
    }

    void SetupSteam()
    {
        for (int i = 0; i < 20 && activeCount < PoolSize; i++)
        {
            bool small = i % 2 == 0;
            Spawn(new Vector2(Random.Range(-290f, 290f), Random.Range(-130f, 130f)),
                new Vector2(Random.Range(-4f, 4f), Random.Range(8f, 18f)),
                small ? new Vector2(2, 2) : new Vector2(3, 2),
                small ? TealBright : Cream,
                small ? 0.28f : 0.20f,
                speed: Random.Range(1.2f, 2.4f), pulseOnly: false);
        }
    }

    void SetupDust(bool warm)
    {
        for (int i = 0; i < 22 && activeCount < PoolSize; i++)
        {
            bool spirit = i % 4 == 0;
            Color col = spirit ? Teal : (warm ? Gold : TealBright);
            Spawn(new Vector2(Random.Range(-300f, 300f), Random.Range(-135f, 135f)),
                new Vector2(Random.Range(-6f, 6f), Random.Range(2f, 8f)),
                spirit || i % 3 == 0 ? new Vector2(2, 2) : new Vector2(1, 1),
                col,
                spirit ? 0.42f : 0.30f,
                speed: Random.Range(1.0f, 2.2f), pulseOnly: false);
        }
    }

    void Spawn(Vector2 pos, Vector2 vel, Vector2 size, Color color, float alpha, float speed, bool pulseOnly,
        float minX = -310f, float maxX = 310f, float minY = -150f, float maxY = 148f)
    {
        ref var p = ref pool[activeCount++];
        p.pos = pos;
        p.vel = vel;
        p.color = color;
        p.baseAlpha = alpha;
        p.speed = speed;
        p.phase = Random.value * Mathf.PI * 2f;
        p.pulseOnly = pulseOnly;
        p.minX = minX; p.maxX = maxX; p.minY = minY; p.maxY = maxY;
        p.rect.sizeDelta = size;
        p.rect.anchoredPosition = new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y));
        p.rect.localRotation = current == Mood.Rain && !pulseOnly ? Quaternion.Euler(0, 0, -9f) : Quaternion.identity;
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
                float drift = current == Mood.Rain ? 0f : Mathf.Sin(t * 0.9f + p.phase) * 6f;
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
                float pulse = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(t * p.speed + p.phase));
                p.image.color = new Color(p.color.r, p.color.g, p.color.b, p.baseAlpha * pulse);
            }
        }
    }
}
