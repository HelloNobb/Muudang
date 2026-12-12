using System.Collections.Generic;

// 제출한 카드로 무당 판정을 내린다.
public static class Judge
{
    // 규칙을 위에서부터 확인해 판정을 돌려준다. Neutral 카드는 세지 않는다.
    public static Verdict Evaluate(List<SceneCardData> submitted, EpisodeData episode)
    {
        if (submitted.Count == 0) return Verdict.Unknown;

        int factCount = 0;
        int fakeCount = 0;
        foreach (var card in submitted)
        {
            if (card.type == CardType.Fact) factCount++;
            else if (card.type == CardType.Fake) fakeCount++;
        }
        if (fakeCount >= factCount) return Verdict.False; // TODO(기획): 같을 때 거짓 처리는 임시 규칙

        foreach (var evidence in episode.requiredEvidence)
            if (!submitted.Contains(evidence)) return Verdict.Fact;
        return Verdict.FactWithEvidence;
    }
}
