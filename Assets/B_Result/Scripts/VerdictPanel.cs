using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 제출 카드로 판정하고, 무당 점괘와 의뢰인 반응을 보여준 뒤 암전하고 복채·평판·신뢰도 변화를 보여준다.
// 나중에 판명되는 의뢰는 손님이 돌아간 뒤 빈 점집에 전화가 와서 반응을 듣는다.
public class VerdictPanel : MonoBehaviour
{
    public SubmitPanel submitPanel;
    public TypingDialogue dialogue;
    public ScreenFader fader;
    public GameObject resultRoot;
    public TMP_Text moneyText;
    public TMP_Text reputationText;
    public TMP_Text trustText;
    public Button nextButton;
    [Header("제출한 기억 공개")]
    public VerdictCard cardPrefab;
    public float cardSpacing = 148f;
    public float frontSeconds = 1.5f;
    public float backSeconds = 0.4f;
    public float countSeconds = 1f;
    public Color gainColor = new Color32(159, 217, 214, 255);
    public Color lossColor = new Color32(226, 86, 107, 255);

    [Header("점집 무대")]
    public GameObject stageRoot; // 점집 배경·의뢰인·탁자·전화기. 결과 리포트 때 끈다
    public Image clientImage;
    public RectTransform phone;

    [Header("연출 시간(초)")]
    public float fadeSeconds = 0.8f;
    public float blackHoldSeconds = 1f; // 암전한 뒤 검은 화면에서 기다리는 시간
    public float clientLeaveSeconds = 1f;
    public float waitBeforeRingSeconds = 1.5f; // 빈 점집에서 전화가 울리기 전 대기
    public float ringSeconds = 2f;
    public int ringShakePixels = 2;
    public float ringShakesPerSecond = 20f;

    public static Verdict Last { get; private set; } // 가장 최근 판정. 엔딩이 후일담을 고를 때 읽는다.

    VerdictResult result;

    void Start()
    {
        resultRoot.SetActive(false);
        dialogue.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        nextButton.onClick.AddListener(() => GameFlow.GoTo(Phase.Shop));
        if (GameState.Instance == null) return;

        EpisodeData episode = GameState.Instance.CurrentEpisode;
        if (phone != null) phone.gameObject.SetActive(episode.delayedOutcome);
        Verdict verdict = Judge.Evaluate(submitPanel.Submitted, episode);
        Last = verdict;
        result = episode.results.Find(r => r.verdict == verdict);
        if (result == null)
        {
            // 데이터가 빠져도 게임이 멈추지 않게 변화 없이 넘어간다.
            Debug.LogError($"VerdictPanel: {episode.name}에 {verdict} 결과가 없다.", episode);
            result = new VerdictResult { verdict = verdict };
        }
        StartCoroutine(Play(episode));
    }

    void Update()
    {
        if (nextButton == null || !nextButton.gameObject.activeInHierarchy || !nextButton.interactable) return;
        var keys = Keyboard.current;
        if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame))
            nextButton.onClick.Invoke();
    }

    // 암전 대기 → 점괘 → 의뢰인 반응(바로 또는 전화로) → 암전 → 결과 리포트 순서로 진행한다.
    IEnumerator Play(EpisodeData episode)
    {
        yield return fader.Fade(1f, 0f); // 제출 화면에서 바로 검은 화면으로 끊는다
        yield return new WaitForSeconds(blackHoldSeconds);
        yield return fader.Fade(0f, fadeSeconds);

        yield return PlayLines(result.shamanLines);
        if (episode.delayedOutcome)
        {
            yield return PlayLines(episode.farewellLines);
            clientImage.CrossFadeAlpha(0f, clientLeaveSeconds, false);
            yield return new WaitForSeconds(clientLeaveSeconds);
            yield return FadeThroughBlack(null);
            yield return new WaitForSeconds(waitBeforeRingSeconds);
            yield return RingPhone();
        }
        yield return PlayLines(result.clientLines);

        yield return FadeThroughBlack(() => stageRoot.SetActive(false));
        yield return RevealCards();
        resultRoot.SetActive(true);
        yield return ApplyAndCount();
    }

    // 왼쪽 슬롯부터 한 장씩 공개한다. 앞서 공개한 카드는 계속 뒤집어 볼 수 있다.
    IEnumerator RevealCards()
    {
        var cards = submitPanel.Submitted;
        if (cards.Count == 0)
        {
            ((RectTransform)resultRoot.transform).anchoredPosition = Vector2.zero;
            ((RectTransform)nextButton.transform).anchoredPosition = new Vector2(0, -72);
            yield break;
        }
        for (int i = 0; i < cards.Count; i++)
        {
            SceneCardData data = cards[i];
            var card = Instantiate(cardPrefab, transform);
            float x = Mathf.Round((i - (cards.Count - 1) * 0.5f) * cardSpacing);
            ((RectTransform)card.transform).anchoredPosition = new Vector2(x, 64);
            yield return card.Reveal(data, submitPanel.PictureFor(data), frontSeconds);
            yield return new WaitForSeconds(backSeconds);
        }
    }

    // 마지막 줄까지 클릭해 넘길 때까지 기다린다. 대사창은 스스로 켜지고 꺼진다.
    IEnumerator PlayLines(List<string> lines)
    {
        bool finished = false;
        dialogue.Play(lines, () => finished = true);
        yield return new WaitUntil(() => finished);
    }

    // 암전하고 검은 화면에서 blackHoldSeconds 기다린 뒤 밝아진다. whileBlack은 검은 동안 화면을 바꿀 때 쓴다.
    IEnumerator FadeThroughBlack(Action whileBlack)
    {
        yield return fader.Fade(1f, fadeSeconds);
        whileBlack?.Invoke();
        yield return new WaitForSeconds(blackHoldSeconds);
        yield return fader.Fade(0f, fadeSeconds);
    }

    // 전화기를 정수 픽셀만큼 좌우로 떨게 해 벨이 울리는 것을 보여준다.
    IEnumerator RingPhone()
    {
        Vector2 home = phone.anchoredPosition;
        for (float time = 0f; time < ringSeconds; time += Time.deltaTime)
        {
            int side = (int)(time * ringShakesPerSecond) % 2 == 0 ? 1 : -1;
            phone.anchoredPosition = home + new Vector2(side * ringShakePixels, 0f);
            yield return null;
        }
        phone.anchoredPosition = home;
    }

    // 결과를 적용하고 세 수치를 countSeconds 동안 세어 올린 뒤 다음 버튼을 띄운다.
    IEnumerator ApplyAndCount()
    {
        GameState state = GameState.Instance;
        int money = state.Money, reputation = state.Reputation, trust = state.Trust;
        state.ApplyResult(result);

        for (float time = 0f; time < countSeconds; time += Time.deltaTime)
        {
            ShowAll(time / countSeconds);
            yield return null;
        }
        ShowAll(1f);
        nextButton.gameObject.SetActive(true);

        // 복채는 MoneyMultiplier가 곱해지므로 데이터 값이 아니라 실제 차이를 보여준다.
        void ShowAll(float t)
        {
            ShowCount(moneyText, money, state.Money, t);
            ShowCount(reputationText, reputation, state.Reputation, t);
            ShowCount(trustText, trust, state.Trust, t);
        }
    }

    // 항목 이름 아래에서 현재 값은 크게, 증감은 그 옆에 작게 표시한다.
    void ShowCount(TMP_Text text, int from, int to, float t)
    {
        int delta = to - from;
        string color = ColorUtility.ToHtmlStringRGB(delta > 0 ? gainColor : delta < 0 ? lossColor : Color.gray);
        text.text = $"{Mathf.RoundToInt(Mathf.Lerp(from, to, t))}<size=12>  <color=#{color}>{delta:+0;-0;0}</color></size>";
    }
}
