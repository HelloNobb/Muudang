using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 최종 복채·평판과 마무리 문구를 보여주고 처음으로 돌려보낸다.
public class EndingScreen : MonoBehaviour
{
    public TMP_Text statsText;
    public TMP_Text closingText;
    public Button restartButton;
    [TextArea] public string goodClosingLine = "용한 신령님이라는 소문이 골목 끝까지 퍼졌다.";
    [TextArea] public string closingLine = "신령님의 하루는 내일도 계속된다.";
    [TextArea] public string badClosingLine = "점집 문 앞이 한산해졌다. 내일은 진짜를 봐야 한다.";

    void Start()
    {
        restartButton.onClick.AddListener(Restart);
        if (GameState.Instance == null)
        {
            closingText.text = closingLine;
            return;
        }
        int money = GameState.Instance.Money;
        int rep = GameState.Instance.Reputation;
        statsText.text = $"최종 복채  {money}\n최종 평판  {rep}";
        closingText.text = rep > 0 ? goodClosingLine : rep < 0 ? badClosingLine : closingLine;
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
