using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 의뢰인 소개, 의뢰 대사, 질문 강조, 지도 펼치기 순서로 진행한다.
public class RequestScreen : MonoBehaviour
{
    public TMP_Text clientText;
    public DialogueBox dialogue;
    public GameObject questionRoot; // 질문과 "지도 펼치기" 버튼을 함께 담는다.
    public TMP_Text questionText;
    public Button mapButton;

    EpisodeData episode;

    void Start()
    {
        GameState state = GameState.Instance;
        if (state == null) return;
        episode = state.CurrentEpisode != null ? state.CurrentEpisode : state.Episodes[state.EpisodeIndex];

        clientText.text = $"의뢰인  {episode.clientName}\n생년월일  {episode.birthDate}";
        questionText.text = episode.question;
        questionRoot.SetActive(false);
        mapButton.onClick.AddListener(OpenMap);
        dialogue.Play(episode.requestLines, ShowQuestion);
    }

    void ShowQuestion()
    {
        dialogue.gameObject.SetActive(false);
        questionRoot.SetActive(true);
    }

    void OpenMap()
    {
        GameState.Instance.StartEpisode(episode);
        GameFlow.GoTo(Phase.Explore);
    }
}
