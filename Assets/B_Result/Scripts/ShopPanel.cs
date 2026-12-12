using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 복채로 업그레이드 3종을 사고 다음 의뢰로 넘어간다.
public class ShopPanel : MonoBehaviour
{
    // 업그레이드 한 줄의 수치와 UI. 가격은 basePrice × priceGrowth^구매횟수.
    [Serializable]
    public class Upgrade
    {
        public int basePrice = 50;       // TODO(기획)
        public float priceGrowth = 1.5f; // TODO(기획)
        public float amount;
        public TMP_Text label;
        public TMP_Text priceText;
        public Button buyButton;

        public int PriceAt(int bought) => Mathf.RoundToInt(basePrice * Mathf.Pow(priceGrowth, bought));
    }

    public Upgrade spirit = new Upgrade { amount = 20 };
    public Upgrade money = new Upgrade { amount = 1.1f };
    public Upgrade trust = new Upgrade { amount = 5 };
    public Button nextButton;

    GameState state;
    ShopProgress progress;

    void Start()
    {
        state = GameState.Instance;
        if (state == null) return;
        if (!state.TryGetComponent(out progress)) progress = state.gameObject.AddComponent<ShopProgress>();

        spirit.buyButton.onClick.AddListener(() =>
            Buy(spirit, ref progress.spirit, () => state.SpiritMax += Mathf.RoundToInt(spirit.amount)));
        money.buyButton.onClick.AddListener(() =>
            Buy(money, ref progress.money, () => state.MoneyMultiplier *= money.amount));
        trust.buyButton.onClick.AddListener(() =>
            Buy(trust, ref progress.trust, () => state.StartTrustBonus += Mathf.RoundToInt(trust.amount)));
        nextButton.onClick.AddListener(NextRequest);
        Refresh();
    }

    void Buy(Upgrade upgrade, ref int bought, Action apply)
    {
        int price = upgrade.PriceAt(bought);
        if (state.Money < price) return;
        state.Money -= price;
        bought++;
        apply();
        state.NotifyStatsChanged();
        Refresh();
    }

    void Refresh()
    {
        spirit.label.text = $"영적능력 최대치 +{spirit.amount:0}   <color=#A79FBF>현재 {state.SpiritMax}</color>";
        money.label.text = $"복채 상승 ×{money.amount:0.##}   <color=#A79FBF>현재 ×{state.MoneyMultiplier:0.##}</color>";
        trust.label.text = $"초기 개인신뢰도 +{trust.amount:0}   <color=#A79FBF>현재 +{state.StartTrustBonus}</color>";
        ShowPrice(spirit, progress.spirit);
        ShowPrice(money, progress.money);
        ShowPrice(trust, progress.trust);
    }

    void ShowPrice(Upgrade upgrade, int bought)
    {
        int price = upgrade.PriceAt(bought);
        upgrade.priceText.text = $"복채 {price}";
        upgrade.buyButton.interactable = state.Money >= price;
    }

    // 남은 에피소드가 있으면 다음 의뢰로, 없으면 엔딩으로 간다.
    void NextRequest()
    {
        state.EpisodeIndex++;
        if (state.EpisodeIndex >= state.Episodes.Count)
        {
            GameFlow.GoTo(Phase.Ending);
            return;
        }
        state.CurrentEpisode = state.Episodes[state.EpisodeIndex];
        GameFlow.GoTo(Phase.Request);
    }
}
