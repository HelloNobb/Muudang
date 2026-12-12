using System;
using System.Collections.Generic;

// 판정 하나에 대한 무당 대사와 보상·벌점.
[Serializable]
public class VerdictResult
{
    public Verdict verdict;
    public List<string> shamanLines = new List<string>();
    public int moneyDelta;
    public int reputationDelta;
    public int trustDelta;
}
