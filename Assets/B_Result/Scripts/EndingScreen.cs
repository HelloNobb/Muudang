using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 다음 날 아침의 무우당 앞을 보여 준다. 판정에 따라 후일담이 달라지고, 평판만큼 손님이 줄을 선다.
// 유령은 남은 영적능력만큼만 또렷하다. 그 뒤 처음으로 돌려보낸다.
public class EndingScreen : MonoBehaviour
{
    public TMP_Text statsText;
    public TMP_Text closingText;
    public Button restartButton;
    [TextArea] public string closingLine = "신령님의 하루는 내일도 계속된다."; // TODO(기획)

    [Header("후일담")]
    public TMP_Text epilogueText;
    // Verdict 순서: 모름, 거짓, 팩트, 근거+팩트. TODO(기획): 에피소드가 늘면 에피소드 데이터로 옮긴다.
    [TextArea] public string[] epilogues = new string[4];

    [Header("줄 선 손님과 유령")]
    public Image[] customers; // 문에서 가까운 순서
    public int reputationPerCustomer = 2; // TODO(기획) 평판 몇 점마다 손님 한 명
    public float customerInterval = 0.45f;
    public Image ghost;
    [Range(0f, 1f)] public float minGhostAlpha = 0.25f;

    void Start()
    {
        closingText.text = closingLine;
        restartButton.onClick.AddListener(Restart);
        foreach (Image customer in customers) customer.gameObject.SetActive(false);
        epilogueText.text = epilogues[(int)VerdictPanel.Last];

        GameState state = GameState.Instance;
        if (state == null) return;
        statsText.text = $"최종 복채  {state.Money}\n최종 평판  {state.Reputation}";
        float left = state.SpiritMax > 0 ? Mathf.Clamp01((float)state.SpiritCurrent / state.SpiritMax) : 1f;
        ghost.color = new Color(1f, 1f, 1f, Mathf.Lerp(minGhostAlpha, 1f, left));
        StartCoroutine(LineUp(Mathf.Clamp(state.Reputation / Mathf.Max(1, reputationPerCustomer), 0, customers.Length)));
    }

    // 손님이 한 명씩 와서 줄을 선다.
    IEnumerator LineUp(int count)
    {
        yield return new WaitForSeconds(1f);
        for (int i = 0; i < count; i++)
        {
            customers[i].gameObject.SetActive(true);
            GameAudio.Play("pop2");
            yield return new WaitForSeconds(customerInterval);
        }
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame))
            Restart();
    }

    // GameState를 없애 다음 판의 Boot가 초기값으로 새로 만들게 하고 시작화면으로 돌아간다.
    void Restart()
    {
        if (GameState.Instance != null) Destroy(GameState.Instance.gameObject);
        SceneManager.LoadScene("Title");
    }
}
