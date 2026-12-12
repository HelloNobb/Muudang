using TMPro;
using UnityEngine;

// 복채·평판·개인신뢰도·영적능력을 화면 위에 표시한다.
public class Hud : MonoBehaviour
{
    public TMP_Text moneyText;
    public TMP_Text reputationText;
    public TMP_Text trustText;
    public TMP_Text spiritText;

    GameState state;

    // GameState가 Awake에서 준비된 뒤인 Start에서 구독한다.
    void Start()
    {
        state = GameState.Instance;
        if (state == null)
        {
            Debug.LogWarning("Hud: GameState가 없어 수치를 표시하지 못한다.", this);
            return;
        }
        state.OnStatsChanged += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (state != null) state.OnStatsChanged -= Refresh;
    }

    void Refresh()
    {
        moneyText.text = $"복채 {state.Money}";
        reputationText.text = $"평판 {state.Reputation}";
        trustText.text = $"신뢰도 {state.Trust}";
        spiritText.text = $"영적능력 {state.SpiritCurrent}/{state.SpiritMax}";
    }
}
