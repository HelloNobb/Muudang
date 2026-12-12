using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 제출 카드로 판정하고, 무당 대사 뒤에 복채·평판·신뢰도 변화를 보여준다.
public class VerdictPanel : MonoBehaviour
{
    public SubmitPanel submitPanel;
    public DialogueBox dialogue;
    public GameObject resultRoot;
    public TMP_Text moneyText;
    public TMP_Text reputationText;
    public TMP_Text trustText;
    public Button nextButton;
    public float countSeconds = 1f;
    public Color gainColor = new Color32(159, 217, 214, 255);
    public Color lossColor = new Color32(226, 86, 107, 255);

    VerdictResult result;

    void Start()
    {
        resultRoot.SetActive(false);
        nextButton.gameObject.SetActive(false);
        nextButton.onClick.AddListener(() => GameFlow.GoTo(Phase.Shop));
        if (GameState.Instance == null) return;

        EpisodeData episode = GameState.Instance.CurrentEpisode;
        Verdict verdict = Judge.Evaluate(submitPanel.Submitted, episode);
        result = episode.results.Find(r => r.verdict == verdict);
        if (result == null)
        {
            // 데이터가 빠져도 게임이 멈추지 않게 변화 없이 넘어간다.
            Debug.LogError($"VerdictPanel: {episode.name}에 {verdict} 결과가 없다.", episode);
            result = new VerdictResult { verdict = verdict };
        }
        dialogue.Play(result.shamanLines, () => StartCoroutine(ApplyAndCount()));
    }

    IEnumerator ApplyAndCount()
    {
        GameState state = GameState.Instance;
        int money = state.Money, reputation = state.Reputation, trust = state.Trust;
        state.ApplyResult(result);

        dialogue.gameObject.SetActive(false);
        resultRoot.SetActive(true);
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
            ShowCount(moneyText, "복채", money, state.Money, t);
            ShowCount(reputationText, "평판", reputation, state.Reputation, t);
            ShowCount(trustText, "신뢰도", trust, state.Trust, t);
        }
    }

    // "복채 160  +60"처럼 세는 중인 값과 증감을 함께 쓴다.
    void ShowCount(TMP_Text text, string label, int from, int to, float t)
    {
        int delta = to - from;
        string color = ColorUtility.ToHtmlStringRGB(delta > 0 ? gainColor : delta < 0 ? lossColor : Color.gray);
        text.text = $"{label}  {Mathf.RoundToInt(Mathf.Lerp(from, to, t))}  <color=#{color}>{delta:+0;-0;0}</color>";
    }
}
