using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 점집 화면: 평판에 비례해 문 밖에 손님을 줄 세운다. 의뢰받기를 누르면 맨 앞 손님이 방석까지 걸어오고,
// 무당 시점 화면으로 넘어가 의뢰를 듣는다. 생년월일 쪽지가 뜨면 유령이 쪽지로 빨려 들어가고 지도로 간다.
public class HubScreen : MonoBehaviour
{
    [SerializeField] GameState gameStatePrefab;
    [SerializeField] ScreenFader fader;

    [Header("손님 줄")]
    [SerializeField] RectTransform room;
    [SerializeField] Image customerPrefab;
    [SerializeField] Sprite[] customerSprites;           // 비어 있으면 프리팹 모양 그대로
    [SerializeField] Sprite[] queueAnimationFrames;      // 대기 손님 Idle 애니메이션 프레임(Queue 폴더)
    [SerializeField] Sprite shadowSprite;                // 손님 발밑 그림자
    [SerializeField] Vector2 queueFront = new Vector2(0, -154); // 맨 앞 손님 위치(화면 중심 기준 픽셀, 닫힌 문 앞)
    [SerializeField] Vector2 queueSpacing = new Vector2(30, 0);
    [SerializeField] int minCustomers = 3;               // 의뢰인 + 아저씨 + 아줌마 기본 대기줄
    [SerializeField] int reputationPerCustomer = 10;     // TODO(기획): 평판 몇마다 한 명 더
    [SerializeField] int maxCustomers = 6;               // TODO(기획)
    [SerializeField] TMP_Text queueText;

    [Header("의뢰받기")]
    [SerializeField] Button requestButton;
    [SerializeField] RectTransform cushion;
    [SerializeField] Vector2 seatOffset = new Vector2(0, 16); // 방석 기준 손님이 멈출 위치
    [SerializeField] float walkSpeed = 90f;                   // 초당 기준 픽셀
    [SerializeField] Sprite[] clientWalkBackFrames;           // 방석까지 걸어갈 때 뒷모습. 0번은 멈춰 선 모습
    [SerializeField] float walkFramesPerSecond = 8f;

    [Header("문 열림 · 노크 연출")]
    [SerializeField] RectTransform doorMask;
    [SerializeField] RectTransform doorLeft;
    [SerializeField] RectTransform doorRight;
    [SerializeField] Image doorLight;
    [SerializeField] GameObject knockBubble;
    [SerializeField] TMP_Text knockText;
    [SerializeField] GameObject shamanBubble;
    [SerializeField] TMP_Text shamanText;
    [SerializeField] AudioClip knockClip;
    [SerializeField] string shamanGreetLine = "들어오세요~";
    [SerializeField] Sprite lanternGlowSprite;
    [SerializeField] float knockIntervalSeconds = 0.22f;
    [SerializeField] float greetCharSeconds = 0.055f;
    [SerializeField] float doorOpenSeconds = 0.42f;
    [SerializeField] float doorSlidePixels = 30f;
    [SerializeField] float afterDoorOpenSeconds = 0.08f;

    [Header("의뢰 듣기(무당 시점)")]
    [SerializeField] GameObject requestView;
    [SerializeField] TypingDialogue dialogue;
    [SerializeField] RectTransform note;        // 생년월일 쪽지
    [SerializeField] TMP_Text noteText;
    [SerializeField] Image ghost;               // 쪽지로 빨려 들어가는 유령

    [Header("연출 시간(초)")]
    [SerializeField] float sceneFadeSeconds = 0.5f;   // 점집 → 무당 시점 전환
    [SerializeField] float beforeNoteSeconds = 1f;    // 생년월일을 들은 뒤 쪽지가 뜨기 전 뜸
    [SerializeField] float notePopSeconds = 0.4f;
    [SerializeField] float noteRise = 24f;
    [SerializeField] float afterNoteSeconds = 1.2f;
    [SerializeField] float ghostAppearSeconds = 0.8f;
    [SerializeField] int ghostScale = 2;              // 나타날 때 유령 크기(정수 배율)
    [SerializeField] float suckSeconds = 1.1f;
    [SerializeField] float suckSpinDegrees = 720f;
    [SerializeField] float afterSuckSeconds = 0.6f;
    [SerializeField] float finalFadeSeconds = 1.5f;

    Image frontCustomer;
    WaitingCustomer frontActor;
    AudioSource sfxSource;
    readonly System.Collections.Generic.List<RectTransform> waitingCustomers = new();
    readonly System.Collections.Generic.List<WaitingCustomer> waitingActors = new();

    // Boot를 거치지 않고 실행했으면 GameState를 만든다.
    void Awake()
    {
        GameStateLoader.EnsureLoaded(gameStatePrefab);
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
    }

    // 평판으로 손님 수를 정해 줄을 세우고 의뢰받기 버튼을 연결한다.
    void Start()
    {
        int count = Mathf.Clamp(minCustomers + GameState.Instance.Reputation / Mathf.Max(1, reputationPerCustomer), minCustomers, maxCustomers);
        for (int i = count - 1; i >= 0; i--) // 뒤 손님부터 만들어 앞 손님이 위에 그려지게 한다
        {
            var customer = Instantiate(customerPrefab, room);
            customer.rectTransform.anchoredPosition = queueFront + queueSpacing * i;

            var persona = i == 0 ? WaitingCustomer.Persona.Client
                : (i % 2 == 1 ? WaitingCustomer.Persona.Uncle : WaitingCustomer.Persona.Ajumma);
            var actor = customer.gameObject.AddComponent<WaitingCustomer>();
            actor.Setup(persona, queueAnimationFrames, shadowSprite, i);

            if (i == 0)
            {
                frontCustomer = customer;
                frontActor = actor;
            }
            else
            {
                waitingCustomers.Add(customer.rectTransform);
                waitingActors.Add(actor);
            }
        }

        queueText.text = $"대기 손님 {count}명";
        requestButton.interactable = count > 0;
        requestButton.onClick.AddListener(() => StartCoroutine(TakeRequest()));
        if (room != null)
        {
            var ambience = ExploreAmbience.Attach(room, 0, lanternGlowSprite);
            ambience.SetMood(ExploreAmbience.Mood.Hub);
        }
        if (knockBubble != null) knockBubble.SetActive(false);
        if (shamanBubble != null) shamanBubble.SetActive(false);
        requestView.SetActive(false);
        dialogue.gameObject.SetActive(false);
        note.gameObject.SetActive(false);
        ghost.gameObject.SetActive(false);
    }

    // 의뢰받기부터 지도로 넘어가기까지의 연출을 순서대로 진행한다.
    IEnumerator TakeRequest()
    {
        requestButton.gameObject.SetActive(false);
        if (queueText != null)
        {
            var badge = queueText.transform.parent != null && queueText.transform.parent.name == "QueuePlate"
                ? queueText.transform.parent.gameObject
                : queueText.gameObject;
            badge.SetActive(false);
        }
        frontActor?.StopIdle();
        yield return PlayKnock();
        yield return PlayShamanGreet();
        foreach (var actor in waitingActors) actor?.ReactToDoorOpen();
        yield return OpenDoor();
        if (shamanBubble != null) shamanBubble.SetActive(false);
        if (afterDoorOpenSeconds > 0f) yield return new WaitForSeconds(afterDoorOpenSeconds);
        if (waitingCustomers.Count > 0) StartCoroutine(AdvanceQueue());
        yield return WalkToCushion();
        yield return new WaitForSeconds(0.12f);

        yield return fader.Fade(1f, sceneFadeSeconds);
        requestView.SetActive(true);
        yield return fader.Fade(0f, sceneFadeSeconds);

        EpisodeData episode = GameState.Instance.CurrentEpisode;
        bool finished = false;
        dialogue.Play(episode.requestLines, () => finished = true);
        yield return new WaitUntil(() => finished);

        yield return new WaitForSeconds(beforeNoteSeconds);
        noteText.text = $"{episode.clientName}\n{episode.birthDate}";
        yield return PopNote();
        yield return new WaitForSeconds(afterNoteSeconds);
        yield return AppearGhost();
        yield return SuckGhostIntoNote();
        yield return new WaitForSeconds(afterSuckSeconds);

        yield return fader.Fade(1f, finalFadeSeconds);
        GameState.Instance.StartEpisode(episode);
        GameFlow.GoTo(Phase.Explore);
    }

    // 문 앞에서 "똑, 똑, 똑" 노크 효과음과 말풍선, 문 미세 울림을 재생한다.
    IEnumerator PlayKnock()
    {
        Vector2 doorHome = doorMask != null ? doorMask.anchoredPosition : Vector2.zero;
        if (knockBubble != null)
        {
            knockBubble.transform.SetAsLastSibling();
            knockBubble.SetActive(true);
        }
        string[] steps = { "똑", "똑똑", "똑똑똑" };
        for (int i = 0; i < steps.Length; i++)
        {
            if (knockClip != null && sfxSource != null)
            {
                sfxSource.pitch = 0.96f + i * 0.04f;
                sfxSource.PlayOneShot(knockClip, 0.85f);
            }
            else GameAudio.Play("pop2");

            if (knockText != null)
            {
                knockText.text = steps[i];
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)knockBubble.transform);
            }
            if (doorMask != null)
            {
                doorMask.anchoredPosition = doorHome + Vector2.up;
                yield return new WaitForSeconds(0.05f);
                doorMask.anchoredPosition = doorHome;
                yield return new WaitForSeconds(Mathf.Max(0.02f, knockIntervalSeconds - 0.05f));
            }
            else yield return new WaitForSeconds(knockIntervalSeconds);
        }
        yield return new WaitForSeconds(0.28f);
        if (knockBubble != null) knockBubble.SetActive(false);
    }

    // 무당 옆에 말풍선을 띄우고 "들어오세요~"를 한 글자씩 타이핑한다.
    IEnumerator PlayShamanGreet()
    {
        if (shamanBubble == null || shamanText == null) yield break;
        shamanBubble.transform.SetAsLastSibling();
        shamanText.text = "";
        shamanBubble.SetActive(true);

        string line = string.IsNullOrEmpty(shamanGreetLine) ? "들어오세요~" : shamanGreetLine;
        for (int i = 1; i <= line.Length; i++)
        {
            shamanText.text = line.Substring(0, i);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)shamanBubble.transform);
            if (!char.IsWhiteSpace(line[i - 1])) GameAudio.Play("blip");
            yield return new WaitForSeconds(greetCharSeconds);
        }
        yield return new WaitForSeconds(0.32f);
    }

    // 닫힌 한지 미닫이문이 좌우로 부드럽게 열리며 실내의 따뜻한 불빛이 돌계단으로 번진다.
    IEnumerator OpenDoor()
    {
        if (doorLeft == null && doorRight == null) yield break;
        GameAudio.Play("door");
        Vector2 leftStart = doorLeft != null ? doorLeft.anchoredPosition : Vector2.zero;
        Vector2 rightStart = doorRight != null ? doorRight.anchoredPosition : Vector2.zero;
        Color lightColor = doorLight != null ? doorLight.color : Color.clear;

        float duration = Mathf.Max(0.05f, doorOpenSeconds);
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float t = Mathf.Clamp01(time / duration);
            // 살짝 걸렸다가 부드럽게 미끄러져 열리는 한옥 미닫이문 감속 곡선
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float offset = Mathf.Round(eased * doorSlidePixels);
            if (doorLeft != null) doorLeft.anchoredPosition = leftStart + Vector2.left * offset;
            if (doorRight != null) doorRight.anchoredPosition = rightStart + Vector2.right * offset;
            if (doorLight != null) doorLight.color = new Color(lightColor.r, lightColor.g, lightColor.b, 0.32f * eased);
            yield return null;
        }
        if (doorLeft != null) doorLeft.anchoredPosition = leftStart + Vector2.left * doorSlidePixels;
        if (doorRight != null) doorRight.anchoredPosition = rightStart + Vector2.right * doorSlidePixels;
        if (doorLight != null) doorLight.color = new Color(lightColor.r, lightColor.g, lightColor.b, 0.32f);
    }

    // 앞 손님이 들어가면 대기 중인 뒷손님들도 자연스럽게 한 칸씩 앞으로 다가선다.
    IEnumerator AdvanceQueue()
    {
        yield return new WaitForSeconds(0.28f);
        var starts = new Vector2[waitingCustomers.Count];
        var targets = new Vector2[waitingCustomers.Count];
        for (int i = 0; i < waitingCustomers.Count; i++)
        {
            starts[i] = waitingCustomers[i].anchoredPosition;
            targets[i] = starts[i] - queueSpacing;
        }
        const float stepSeconds = 0.45f;
        for (float time = 0f; time < stepSeconds; time += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, time / stepSeconds);
            for (int i = 0; i < waitingCustomers.Count; i++)
            {
                if (waitingCustomers[i] == null) continue;
                Vector2 p = Vector2.Lerp(starts[i], targets[i], t);
                waitingCustomers[i].anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            }
            yield return null;
        }
        for (int i = 0; i < waitingCustomers.Count; i++)
            if (waitingCustomers[i] != null) waitingCustomers[i].anchoredPosition = targets[i];
    }

    // 맨 앞 손님을 뒷모습 걷기 프레임을 넘기며 방석까지 정수 픽셀 단위로 걷게 한다.
    IEnumerator WalkToCushion()
    {
        RectTransform rect = frontCustomer.rectTransform;
        Vector2 seat = cushion.anchoredPosition + seatOffset;
        Vector2 position = rect.anchoredPosition;
        bool animate = clientWalkBackFrames != null && clientWalkBackFrames.Length > 0; // 빌더로 연결하기 전 씬에서는 비어 있다
        for (float time = 0f; position != seat; time += Time.deltaTime)
        {
            position = Vector2.MoveTowards(position, seat, walkSpeed * Time.deltaTime);
            rect.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            if (animate) frontCustomer.sprite = clientWalkBackFrames[(int)(time * walkFramesPerSecond) % clientWalkBackFrames.Length];
            yield return null;
        }
        if (animate) frontCustomer.sprite = clientWalkBackFrames[0];
    }

    // 원본 픽셀 크기를 유지한 채 쪽지가 아래에서 올라온다.
    IEnumerator PopNote()
    {
        note.gameObject.SetActive(true);
        Vector2 end = note.anchoredPosition;
        for (float time = 0f; time < notePopSeconds; time += Time.deltaTime)
        {
            float t = 1f - time / notePopSeconds;
            note.anchoredPosition = end + Vector2.down * Mathf.Round(noteRise * t * t);
            yield return null;
        }
        note.anchoredPosition = end;
    }

    // 유령이 투명한 상태에서 서서히 나타난다.
    IEnumerator AppearGhost()
    {
        ghost.gameObject.SetActive(true);
        ghost.rectTransform.localScale = Vector3.one * ghostScale;
        for (float time = 0f; time < ghostAppearSeconds; time += Time.deltaTime)
        {
            SetGhostAlpha(time / ghostAppearSeconds);
            yield return null;
        }
        SetGhostAlpha(1f);
    }

    // 유령이 짧게 버티다 확 빨라지며, 빙글 돌고 작아지고 옅어지면서 쪽지로 빨려 들어간다.
    IEnumerator SuckGhostIntoNote()
    {
        RectTransform rect = ghost.rectTransform;
        Vector2 start = rect.anchoredPosition;
        for (float time = 0f; time < suckSeconds; time += Time.deltaTime)
        {
            float progress = time / suckSeconds;
            float eased = progress * progress * progress * progress;
            Vector2 position = Vector2.Lerp(start, note.anchoredPosition, eased);
            rect.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
            rect.localScale = Vector3.one * Mathf.Max(1, Mathf.Round(ghostScale * (1f - eased)));
            rect.localRotation = Quaternion.Euler(0f, 0f, suckSpinDegrees * eased);
            SetGhostAlpha(1f - eased);
            yield return null;
        }
        ghost.gameObject.SetActive(false);
    }

    // 유령 이미지의 투명도를 바꾼다.
    void SetGhostAlpha(float alpha)
    {
        Color color = ghost.color;
        color.a = alpha;
        ghost.color = color;
    }
}
