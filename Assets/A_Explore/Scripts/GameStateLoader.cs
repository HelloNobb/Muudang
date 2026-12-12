using UnityEngine;

// A 씬을 단독 실행했을 때 GameState가 없으면 프리팹으로 만들고 첫 에피소드를 시작한다.
public static class GameStateLoader
{
    // GameState가 이미 있으면 아무것도 하지 않는다.
    public static void EnsureLoaded(GameState prefab)
    {
        if (GameState.Instance != null) return;
        Object.Instantiate(prefab);
        GameState.Instance.StartEpisode(GameState.Instance.Episodes[0]);
    }
}
