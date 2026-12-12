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
    [TextArea] public string closingLine = "신령님의 하루는 내일도 계속된다."; // TODO(기획)

    void Start()
    {
        closingText.text = closingLine;
        restartButton.onClick.AddListener(Restart);
        if (GameState.Instance == null) return;
        statsText.text = $"최종 복채  {GameState.Instance.Money}\n최종 평판  {GameState.Instance.Reputation}";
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
