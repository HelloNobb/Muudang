// 장면 카드의 진위 종류.
public enum CardType { Fact, Fake, Neutral }

// 무당 판정 결과: 모름 / 거짓 / 팩트 / 근거+팩트.
public enum Verdict { Unknown, False, Fact, FactWithEvidence }

// 게임 진행 단계.
public enum Phase { Boot, Request, Explore, Submit, Verdict, Shop, Ending }
