using System;
using System.Collections.Generic;
using UnityEngine;

// 씬을 넘어 유지되는 플레이 상태 싱글톤. Boot 씬에 배치한다.
public class GameState : MonoBehaviour
{
    public static GameState Instance { get; private set; }

    public int SpiritCurrent;
    public int SpiritMax = 100;
    public int Money;
    public int Reputation;
    public int Trust;
    public float MoneyMultiplier = 1f;
    public int StartTrustBonus;
    public int BaseTrust = 50; // TODO(기획)

    public List<EpisodeData> Episodes = new List<EpisodeData>();
    public int EpisodeIndex;
    public EpisodeData CurrentEpisode;
    public List<SceneCardData> CollectedCards = new List<SceneCardData>();

    public event Action OnStatsChanged;
    public event Action OnSpiritDepleted;

    // 중복 인스턴스를 제거하고 씬 전환에도 살아남게 한다.
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // 영적능력이 충분하면 차감하고 true, 모자라면 차감 없이 false.
    public bool TrySpendSpirit(int amount)
    {
        if (amount > SpiritCurrent) return false;
        SpiritCurrent -= amount;
        NotifyStatsChanged();
        if (SpiritCurrent <= 0) OnSpiritDepleted?.Invoke();
        return true;
    }

    // 조회한 장면 카드를 모은 목록에 넣는다.
    public void AddCard(SceneCardData card)
    {
        if (!CollectedCards.Contains(card)) CollectedCards.Add(card);
    }

    // 에피소드를 시작하며 카드·영적능력·신뢰도를 초기화한다.
    public void StartEpisode(EpisodeData episode)
    {
        CurrentEpisode = episode;
        EpisodeIndex = Episodes.IndexOf(episode);
        CollectedCards.Clear();
        SpiritCurrent = SpiritMax;
        Trust = BaseTrust + StartTrustBonus;
        NotifyStatsChanged();
    }

    // 판정 결과의 복채·평판·신뢰도 변화를 반영한다. 양수 복채에만 배율을 곱한다.
    public void ApplyResult(VerdictResult result)
    {
        Money += result.moneyDelta > 0 ? Mathf.RoundToInt(result.moneyDelta * MoneyMultiplier) : result.moneyDelta;
        Reputation += result.reputationDelta;
        Trust += result.trustDelta;
        NotifyStatsChanged();
    }

    // 값을 바꾼 뒤 HUD 등에 알린다.
    public void NotifyStatsChanged()
    {
        OnStatsChanged?.Invoke();
    }
}
