using UnityEngine;

// Boot 씬 진입점: GameState를 준비하고 첫 에피소드를 시작한 뒤 다음 Phase로 보낸다.
public class BootLoader : MonoBehaviour
{
    [SerializeField] GameState gameStatePrefab;
    [SerializeField] bool skipRequestForDebug; // TODO(cheat): 켜면 Hub·Request를 건너뛰고 바로 Explore

    // GameState가 없으면 프리팹으로 만들고, 첫 에피소드로 게임을 시작한다.
    void Start()
    {
        if (GameState.Instance == null) Instantiate(gameStatePrefab);
        var state = GameState.Instance;
        state.StartEpisode(state.Episodes[0]);
        GameFlow.GoTo(skipRequestForDebug ? Phase.Explore : Phase.Hub);
    }
}
