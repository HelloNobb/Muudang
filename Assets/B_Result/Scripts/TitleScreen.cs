using UnityEngine;
using UnityEngine.UI;

// 시작화면. 시작하기를 누르면 인트로 컷신을 튼다.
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
