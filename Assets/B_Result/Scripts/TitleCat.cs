using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 점집 앞을 오가는 고양이. 걷고, 앉고, 그루밍하고, 기지개를 켠다.
// 앉아 있을 때 마우스가 가까우면 쳐다보고, 누르면 좋아한다.
public class TitleCat : MonoBehaviour, IPointerClickHandler
{
    public Image body;
    public Image heart;
    public Sprite[] walk;
    public Sprite[] sit; // 눈 뜸, 눈 감음, 꼬리 듦, 올려다봄
    public Sprite[] groom; // 발 들기, 핥기, 볼 문지르기, 귀 문지르기
    public Sprite[] stretch; // 서기, 앞으로 숙이기, 하품, 등 말기

    public float speed = 22f; // 초당 픽셀
    public float stepsPerSecond = 5f;
    public Vector2 range = new Vector2(70f, 575f); // 걸어 다니는 좌우 범위
    public float firstStop = 400f; // 처음 걸어와 멈추는 점집 앞
    public float lookDistance = 110f;

    RectTransform rect;
    RectTransform area;
    float x;

    void Awake()
    {
        rect = (RectTransform)transform;
        area = (RectTransform)transform.parent;
        x = rect.anchoredPosition.x;
    }

    void OnEnable()
    {
        heart.gameObject.SetActive(false);
        StartCoroutine(FirstVisit());
    }

    // 시작화면을 켜면 새 게임 버튼 아래에서 점집 앞까지 걸어와 동작을 한 번씩 보여 준다.
    IEnumerator FirstVisit()
    {
        yield return WalkTo(firstStop);
        yield return Sit(1.5f);
        yield return Groom();
        yield return Sit(1f);
        yield return Stretch();
        yield return Live();
    }

    IEnumerator Live()
    {
        while (true)
        {
            yield return Sit(Random.Range(2f, 5f));
            float pick = Random.value;
            if (pick < 0.4f) yield return Groom();
            else if (pick < 0.65f) yield return Stretch();
            else
            {
                float target = Random.Range(range.x, range.y);
                if (Mathf.Abs(target - x) < 60f) target = x < (range.x + range.y) / 2f ? range.y : range.x; // 제자리걸음을 막는다.
                yield return WalkTo(target);
            }
        }
    }

    IEnumerator WalkTo(float target)
    {
        Face(target);
        for (float time = 0f; !Mathf.Approximately(x, target); time += Time.deltaTime)
        {
            x = Mathf.MoveTowards(x, target, speed * Time.deltaTime);
            rect.anchoredPosition = new Vector2(Mathf.Round(x), rect.anchoredPosition.y);
            body.sprite = walk[(int)(time * stepsPerSecond) % walk.Length];
            yield return null;
        }
    }

    IEnumerator Sit(float seconds)
    {
        float blinkAt = Random.Range(0.8f, 2f);
        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            bool near = TitleScreen.TryGetCursor(area, out Vector2 cursor)
                && Vector2.Distance(cursor, rect.anchoredPosition) < lookDistance;
            if (near) Face(cursor.x);

            if (time > blinkAt + 0.2f) blinkAt = time + Random.Range(1.5f, 3.5f);
            if (time > blinkAt) body.sprite = sit[1];
            else if (near && cursor.y > rect.anchoredPosition.y + 40f) body.sprite = sit[3];
            else body.sprite = sit[time % 3f > 2.2f ? 2 : 0]; // 가끔 꼬리를 든다.
            yield return null;
        }
    }

    IEnumerator Groom()
    {
        yield return Show(groom[0], 0.5f);
        for (int i = 0; i < 4; i++)
        {
            yield return Show(groom[1], 0.35f);
            yield return Show(groom[0], 0.25f);
        }
        for (int i = 0; i < 3; i++)
        {
            yield return Show(groom[2], 0.4f);
            yield return Show(groom[3], 0.4f);
        }
        yield return Show(groom[0], 0.4f);
    }

    IEnumerator Stretch()
    {
        yield return Show(stretch[0], 0.5f);
        yield return Show(stretch[1], 0.8f);
        yield return Show(stretch[2], 1.4f);
        yield return Show(stretch[1], 0.4f);
        yield return Show(stretch[3], 1f);
        yield return Show(stretch[0], 0.5f);
    }

    IEnumerator Show(Sprite sprite, float seconds)
    {
        body.sprite = sprite;
        yield return new WaitForSeconds(seconds);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        StopAllCoroutines();
        StartCoroutine(Petted());
    }

    // 눈을 감고 좋아한다. 하트가 떠올랐다 사라진다.
    IEnumerator Petted()
    {
        body.sprite = sit[1];
        heart.gameObject.SetActive(true);
        for (float time = 0f; time < 1.6f; time += Time.deltaTime)
        {
            heart.rectTransform.anchoredPosition = new Vector2(0f, 32f + Mathf.Round(time * 8f));
            yield return null;
        }
        heart.gameObject.SetActive(false);
        yield return Live();
    }

    // 그림은 오른쪽을 보고 있다.
    void Face(float targetX)
    {
        if (Mathf.Abs(targetX - x) > 4f) body.rectTransform.localScale = new Vector3(targetX < x ? -1f : 1f, 1f, 1f);
    }
}
