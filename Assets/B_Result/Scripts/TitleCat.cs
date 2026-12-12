using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 점집 앞을 오가는 고양이. 걷고, 앉고, 그루밍하고, 기지개를 켠다.
// 앉아 있을 때 마우스가 가까우면 돌아보고, 누르면 눈을 감고 좋아한다.
// 모든 동작은 선 자세나 앉은 자세에서 시작하고 끝난다. 그래서 어떤 순서로 이어도 위치가 튀지 않는다.
public class TitleCat : MonoBehaviour, IPointerClickHandler
{
    // cat_sheet.png의 (첫 칸, 칸 수). 시트를 만든 rig.py가 출력하는 값과 같아야 한다.
    static readonly (int start, int count) Walk = (0, 18), Step = (18, 6), SitDown = (24, 14), Sitting = (38, 40), LookUp = (78, 6),
        TurnStand = (84, 11), TurnSit = (95, 11), PawUp = (106, 10), Lick = (116, 12), Rub = (128, 20), Stretch = (148, 94), Blink = (242, 2);
    const int Columns = 16, Rows = 16;

    public RawImage body;
    public RawImage eyelids; // 앉아 있을 때만 몸 위에 겹치는 눈꺼풀
    public Image heart;

    public float walkSpeed = 24f; // 초당 픽셀. 1픽셀에 걷기 그림이 한 장씩 넘어가 발이 미끄러지지 않는다.
    public float framesPerSecond = 20f;
    public Vector2 range = new Vector2(70f, 570f); // 걸어 다니는 좌우 범위
    public float firstStop = 400f; // 처음 걸어와 멈추는 점집 앞
    public float lookDistance = 110f;

    RectTransform rect;
    RectTransform area;
    float x;
    int facing = 1; // 1이면 오른쪽
    float pettedUntil;
    Coroutine heartRoutine;

    bool Petted => Time.time < pettedUntil;

    void Awake()
    {
        rect = (RectTransform)transform;
        area = (RectTransform)transform.parent;
        x = rect.anchoredPosition.x;
    }

    void OnEnable()
    {
        heart.gameObject.SetActive(false);
        eyelids.enabled = false;
        StartCoroutine(Live());
    }

    // 시작화면을 켜면 새 게임 버튼 아래에서 점집 앞까지 걸어와 동작을 한 번씩 보여 준 뒤, 무작위로 이어 간다.
    IEnumerator Live()
    {
        yield return GoTo(firstStop);
        yield return Sit(1.5f);
        yield return Groom();
        yield return Sit(1f);
        yield return StretchOut();
        while (true)
        {
            yield return Sit(Random.Range(2f, 5f));
            float pick = Random.value;
            if (pick < 0.3f) yield return Groom();
            else if (pick < 0.5f) yield return StretchOut();
            else
            {
                float target = Random.Range(range.x, range.y);
                if (Mathf.Abs(target - x) < 70f) target = x < (range.x + range.y) / 2f ? range.y : range.x; // 너무 짧게 걷지 않는다.
                yield return Play(SitDown, framesPerSecond, true);
                yield return GoTo(target);
            }
        }
    }

    // 선 자세에서 시작해 target 근처까지 걸어간 뒤 앉는다.
    IEnumerator GoTo(float target)
    {
        int direction = target < x ? -1 : 1;
        if (direction != facing) yield return Turn(TurnStand);
        yield return Play(Step, framesPerSecond);

        // 걷기 한 바퀴 단위로만 멈춰서, 멈출 때 다리가 순간이동하지 않는다.
        int cycles = Mathf.Max(1, Mathf.FloorToInt(Mathf.Abs(target - x) / Walk.count));
        float start = x, total = cycles * Walk.count, pace = walkSpeed * 0.5f;
        for (float walked = 0f; walked < total; walked = Mathf.Min(total, walked + pace * Time.deltaTime))
        {
            if (Petted) total = Mathf.Ceil(Mathf.Max(walked, 1f) / Walk.count) * Walk.count;
            float goal = Mathf.Min(walkSpeed, walkSpeed * 0.5f + (total - walked)); // 멈추기 전에 걸음을 늦춘다.
            pace = Mathf.MoveTowards(pace, goal, walkSpeed * Time.deltaTime);
            int pixels = (int)walked;
            x = start + direction * pixels;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            Show(body, Walk.start + pixels % Walk.count);
            yield return null;
        }
        x = start + direction * total;
        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);

        yield return Play(Step, framesPerSecond, true);
        yield return Play(SitDown, framesPerSecond);
    }

    // 앉아서 꼬리를 흔들고 눈을 깜빡인다. 꼬리가 처음 자리로 돌아온 순간에만 다음 동작으로 넘어간다.
    IEnumerator Sit(float seconds)
    {
        const float tailFramesPerSecond = 12f;
        float blinkAt = Random.Range(0.8f, 2f);
        float tail = 0f;
        float lookAgainAt = 0f; // 마우스가 계속 위에 있어도 고개를 쉬지 않고 들었다 내리지 않게 한다.
        for (float time = 0f; ; time += Time.deltaTime)
        {
            bool near = TitleScreen.TryGetCursor(area, out Vector2 cursor)
                && Vector2.Distance(cursor, rect.anchoredPosition) < lookDistance;
            bool behind = near && (cursor.x - x) * facing < -16f;
            bool above = near && !behind && time >= lookAgainAt && cursor.y > rect.anchoredPosition.y + 45f;
            bool leaving = !Petted && (time >= seconds || behind || above);

            float before = tail;
            tail += Time.deltaTime * tailFramesPerSecond * (leaving ? 3f : 1f); // 떠날 때는 꼬리를 빨리 마저 흔든다.
            bool wrapped = (int)(tail / Sitting.count) > (int)(before / Sitting.count);
            if (leaving && (wrapped || before == 0f))
            {
                Show(body, Sitting.start);
                eyelids.enabled = false;
                if (behind) yield return Turn(TurnSit);
                else if (above)
                {
                    yield return Look();
                    lookAgainAt = time + 5f;
                }
                else yield break;
                tail = 0f;
                seconds = Mathf.Max(seconds, time + 1f);
                yield return null;
                continue;
            }
            Show(body, Sitting.start + (int)tail % Sitting.count);

            if (time > blinkAt + 0.24f) blinkAt = time + Random.Range(1.5f, 4f);
            float closing = time - blinkAt;
            eyelids.enabled = Petted || closing > 0f;
            Show(eyelids, Blink.start + (Petted || (closing > 0.06f && closing < 0.18f) ? 1 : 0)); // 반쯤, 완전히, 다시 반쯤
            yield return null;
        }
    }

    // 고개를 들어 마우스를 올려다본다. 마우스가 멀어지면 내린다.
    IEnumerator Look()
    {
        yield return Play(LookUp, 14f);
        for (float time = 0f; time < 4f && !Petted; time += Time.deltaTime)
        {
            bool still = TitleScreen.TryGetCursor(area, out Vector2 cursor)
                && Vector2.Distance(cursor, rect.anchoredPosition) < lookDistance && (cursor.x - x) * facing > -16f;
            if (!still && time > 0.6f) break;
            yield return null;
        }
        yield return Play(LookUp, 14f, true);
    }

    IEnumerator Groom()
    {
        yield return Play(PawUp, framesPerSecond);
        for (int i = 0; i < 5 && !Petted; i++) yield return Play(Lick, 15f);
        for (int i = 0; i < 3 && !Petted; i++) yield return Play(Rub, 18f);
        yield return Play(PawUp, framesPerSecond, true);
    }

    IEnumerator StretchOut()
    {
        yield return Play(SitDown, framesPerSecond, true);
        yield return Play(Stretch, 22f);
        yield return Play(SitDown, framesPerSecond);
    }

    IEnumerator Turn((int start, int count) clip)
    {
        yield return Play(clip, framesPerSecond);
        facing = -facing;
        body.rectTransform.localScale = new Vector3(facing, 1f, 1f); // 돌기의 마지막 장은 첫 장을 뒤집은 것과 같다.
        Show(body, clip.start);
    }

    IEnumerator Play((int start, int count) clip, float speed, bool backwards = false)
    {
        for (float frame = 0f; frame < clip.count; frame += Time.deltaTime * speed)
        {
            int i = (int)frame;
            Show(body, clip.start + (backwards ? clip.count - 1 - i : i));
            yield return null;
        }
    }

    static void Show(RawImage image, int cell)
    {
        image.uvRect = new Rect((float)(cell % Columns) / Columns, 1f - (float)(cell / Columns + 1) / Rows, 1f / Columns, 1f / Rows);
    }

    // 하던 동작을 끊지 않고 하트만 바로 띄운다. 걷거나 그루밍하던 중이면 마무리하고 앉아 눈을 감는다.
    public void OnPointerClick(PointerEventData eventData)
    {
        pettedUntil = Time.time + 2.5f;
        if (heartRoutine != null) StopCoroutine(heartRoutine);
        heartRoutine = StartCoroutine(ShowHeart());
    }

    IEnumerator ShowHeart()
    {
        heart.gameObject.SetActive(true);
        for (float time = 0f; time < 1.8f; time += Time.deltaTime)
        {
            heart.rectTransform.anchoredPosition = new Vector2(2f * Mathf.Sin(time * 4f), 34f + time * 9f);
            heart.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1.8f - time) * 2f));
            yield return null;
        }
        heart.gameObject.SetActive(false);
    }
}
