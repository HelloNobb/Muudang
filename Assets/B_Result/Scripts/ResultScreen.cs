using UnityEngine;

// Result 씬에서 Phase에 맞는 패널 하나만 켠다.
public class ResultScreen : MonoBehaviour
{
    public GameObject submitPanel;
    public GameObject verdictPanel;
    public GameObject shopPanel;

    void Start()
    {
        GameFlow.OnPhaseChanged += Show;
        Show(GameFlow.Current);
    }

    void OnDestroy()
    {
        GameFlow.OnPhaseChanged -= Show;
    }

    void Show(Phase phase)
    {
        submitPanel.SetActive(phase == Phase.Submit);
        verdictPanel.SetActive(phase == Phase.Verdict);
        shopPanel.SetActive(phase == Phase.Shop);
    }
}
