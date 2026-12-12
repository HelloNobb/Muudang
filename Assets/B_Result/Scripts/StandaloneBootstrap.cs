using System.Collections.Generic;
using UnityEngine;

// B 씬만 바로 실행했을 때 GameState를 만들어 준다. Boot를 거쳐 왔으면 아무것도 하지 않는다.
[DefaultExecutionOrder(-100)]
public class StandaloneBootstrap : MonoBehaviour
{
    public List<EpisodeData> episodes = new List<EpisodeData>();
    public Phase startPhase;

    [Header("디버그: 에피소드 카드를 미리 모은 상태로 시작")]
    public bool prefillCards;
    public int prefillCount = 5;

    void Awake()
    {
        if (GameState.Instance != null) return;
        if (episodes.Count == 0)
        {
            Debug.LogError("StandaloneBootstrap: episodes가 비어 있다. 에피소드 에셋을 인스펙터에 넣을 것.", this);
            return;
        }

        GameState state = new GameObject("GameState (단독 실행)").AddComponent<GameState>();
        state.Episodes = new List<EpisodeData>(episodes);
        state.StartEpisode(episodes[0]);
        if (prefillCards) Prefill(state);
        GameFlow.GoTo(startPhase);
    }

    // 장소 순서대로 소품의 카드를 prefillCount장까지 넣는다.
    void Prefill(GameState state)
    {
        foreach (LocationData location in state.CurrentEpisode.locations)
            foreach (PropData prop in location.props)
                if (prop.card != null && state.CollectedCards.Count < prefillCount) state.AddCard(prop.card);
    }
}
