using System;
using System.Collections.Generic;

// 판정 하나에 대한 무당 대사와 보상·벌점.
[Serializable]
public class VerdictResult
{
    public Verdict verdict;
    public List<string> shamanLines = new List<string>();
    public List<string> clientLines = new List<string>(); // 점괘를 들은 의뢰인 반응. delayedOutcome 의뢰면 전화 대사
    public int moneyDelta;
    public int reputationDelta;
    public int trustDelta;
}
