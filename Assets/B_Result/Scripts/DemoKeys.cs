using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 시연용 숨은 단축키. 시연 중 막히거나 시간이 모자랄 때 쓴다.
// F1 다음 장면으로 (탐색에서는 필수 근거를 챙겨 제출로, 제출에서는 필수 근거를 올려 전한다)
// F2 영적능력 가득 채우기   F4 처음으로
public class DemoKeys : MonoBehaviour
{
    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        if (keys.f1Key.wasPressedThisFrame) Next();
        else if (keys.f2Key.wasPressedThisFrame) Refill();
        else if (keys.f4Key.wasPressedThisFrame) Restart();
    }

    public void Next()
    {
        GameState state = GameState.Instance;
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "Title") GameFlow.GoTo(Phase.Boot);
        else if (scene == "Ending") Restart();
        else if (state == null) return;
        else if (scene == "Hub")
        {
            state.StartEpisode(state.CurrentEpisode != null ? state.CurrentEpisode : state.Episodes[0]);
            GameFlow.GoTo(Phase.Explore);
        }
        else if (scene == "Explore")
        {
            foreach (SceneCardData card in state.CurrentEpisode.requiredEvidence) state.AddCard(card);
            GameFlow.GoTo(Phase.Submit);
        }
        else if (scene == "Result") NextInResult(state);
    }

    void NextInResult(GameState state)
    {
        if (GameFlow.Current == Phase.Submit)
        {
            var panel = FindAnyObjectByType<SubmitPanel>();
            if (panel == null) return;
            foreach (DraggableCard card in FindObjectsByType<DraggableCard>(FindObjectsSortMode.None))
            {
                if (card.InSlot || !state.CurrentEpisode.requiredEvidence.Contains(card.Data)) continue;
                CardSlot free = System.Array.Find(panel.slots, slot => slot.Card == null);
                if (free == null) break;
                free.Assign(card);
            }
            panel.submitButton.onClick.Invoke();
        }
        else if (GameFlow.Current == Phase.Verdict)
        {
            var verdict = FindAnyObjectByType<VerdictPanel>();
            if (verdict == null) return;
            if (verdict.nextButton.gameObject.activeInHierarchy) verdict.nextButton.onClick.Invoke();
            else if (verdict.dialogue.gameObject.activeInHierarchy) verdict.dialogue.OnPointerClick(null); // 대사를 넘긴다
        }
        else if (GameFlow.Current == Phase.Shop)
        {
            var shop = FindAnyObjectByType<ShopPanel>();
            if (shop != null) shop.nextButton.onClick.Invoke();
        }
    }

    void Refill()
    {
        GameState state = GameState.Instance;
        if (state == null) return;
        state.SpiritCurrent = state.SpiritMax;
        state.NotifyStatsChanged();
    }

    void Restart()
    {
        if (GameState.Instance != null) Destroy(GameState.Instance.gameObject);
        SceneManager.LoadScene("Title");
    }
}
