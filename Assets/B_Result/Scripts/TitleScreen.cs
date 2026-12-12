using UnityEngine;
using UnityEngine.UI;

// 시작화면. 새 게임을 누르면 인트로 컷신을 틀고, 인트로가 끝나면 게임이 시작된다.
public class TitleScreen : MonoBehaviour
{
    public IntroScreen intro;
    public Button startButton;
    public Button quitButton;

    void Start()
    {
        startButton.onClick.AddListener(PlayIntro);
        quitButton.onClick.AddListener(() => Application.Quit());
    }

    void PlayIntro()
    {
        gameObject.SetActive(false);
        intro.gameObject.SetActive(true);
    }
}
