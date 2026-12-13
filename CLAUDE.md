# 게임잼 프로젝트:무우당 Muudang

## 상황
- 2인 게임잼, 둘 다 개발자. 마감 2026-12-13. PC, 2D. Unity + C#.
- 한 레포에서 개발자 A, B가 각자 에이전트와 동시에 작업한다.
- 시간이 매우 부족하다. 완성도보다 "처음부터 끝까지 한 바퀴 돌아가는 것"이 최우선이다.

## 게임 요약
급사한 무직 백수가 신내림 받던 무당에게 불려가 강제로 신으로 모셔졌다. 존재를 유지하려면
의뢰인의 사연과 관련된 장소를 뒤져 장면을 모으고, 무당의 점을 도와야 한다.
주제 "모든 이득에는 대가가 있다": 장면을 조회할 때마다 영적능력이 줄어든다.

## 게임 흐름 (Phase)
Boot → Hub(점집: 손님 줄, 의뢰받기) → Request(의뢰 듣기) → Explore(지도·장소 탐색) → Submit(장면 1~3장 제출)
→ Verdict(무당 판정) → Shop(업그레이드) → 다음 의뢰면 Hub, 끝이면 Ending

## 담당
- A: _Shared 최초 작성, Boot, Hub(점집 메인 화면), Explore, 에피소드1 데이터 에셋, 한글 폰트
- B: Request, Submit, Verdict, Shop, Ending, HUD

## 폴더·씬 규칙 (병합 충돌 방지)
- Assets/_Shared/   공용 (Scripts/Data, Scripts/Core, Fonts, Data/Episodes)
- Assets/A_Explore/ A 전용
- Assets/B_Result/  B 전용
- 씬: Boot.unity, Hub.unity, Explore.unity → A / Request.unity, Result.unity, Ending.unity → B
- 자기 폴더와 자기 씬만 수정한다.
- _Shared는 A가 맨 처음 만들어 푸시한다. 이후 _Shared를 바꿔야 하면 작업을 멈추고
  사람에게 "무엇을, 왜" 먼저 보고한다. 이름 변경·삭제는 금지.
- .unity / .prefab / .asset 파일의 YAML을 직접 편집하지 않는다. 에디터 세팅이 필요하면
  (1) Editor 스크립트 메뉴(Tools/Jam/...)로 자동 생성하거나
  (2) 사람이 에디터에서 할 일을 번호 붙인 체크리스트로 알려준다.
- 새 스크립트·폴더는 .meta까지 같이 커밋한다 (GUID가 갈리면 씬 참조가 깨진다).
- 커밋은 작게, 메시지 앞에 [A] 또는 [B]를 붙인다.
- 새 패키지 설치 금지 (TextMeshPro 제외).
- 기획이 비어 있는 부분은 임의로 확정하지 말고, 임시값 + `// TODO(기획)` 주석으로 두고 보고한다.

## 공용 데이터 (ScriptableObject, Assets/_Shared/Scripts/Data)
enum CardType { Fact, Fake, Neutral }
enum Verdict  { Unknown, False, Fact, FactWithEvidence }   // 모름 / 거짓 / 팩트 / 근거+팩트
enum Phase    { Boot, Request, Explore, Submit, Verdict, Shop, Ending, Hub }   // 새 값은 맨 뒤에만 추가

SceneCardData   : string id, string title, string description, Sprite image(null 허용), CardType type
PropData        : string id, string displayName, int spiritCost, SceneCardData card,
                  Vector2 position (장소 화면 안 위치, 0~1 비율),
                  PropData unlockAfter (선택. 비어 있으면 처음부터 조회 가능)
LocationData    : string id, string displayName, Sprite background (null 허용),
                  Vector2 mapPosition (0~1 비율), List<PropData> props
EpisodeData     : string id, string clientName, string birthDate, string question,
                  List<string> requestLines (의뢰 장면 대사, "화자: 내용" 형식),
                  List<LocationData> locations, float timeLimitSeconds,
                  List<SceneCardData> requiredEvidence,
                  List<VerdictResult> results (Verdict별 1개)
[Serializable] VerdictResult : Verdict verdict, List<string> shamanLines,
                  int moneyDelta, int reputationDelta, int trustDelta

## 공용 상태 (Assets/_Shared/Scripts/Core)
GameState (싱글톤 `GameState.Instance`, DontDestroyOnLoad, Boot 씬에서 생성)
- int SpiritCurrent, SpiritMax(시작 100), Money(시작 0), Reputation(시작 0), Trust
- float MoneyMultiplier (시작 1.0)    // 업그레이드: 복채 상승
- int StartTrustBonus (시작 0)        // 업그레이드: 초기 개인신뢰도 상승
- int BaseTrust (시작 50)             // TODO(기획)
- List<EpisodeData> Episodes, int EpisodeIndex, EpisodeData CurrentEpisode
- List<SceneCardData> CollectedCards
- 위 값은 public 필드다. 초기값은 인스펙터에서 바꾼다. 직접 바꾼 뒤에는 NotifyStatsChanged()를 부른다.
- bool TrySpendSpirit(int amount)     // 모자라면 false, 차감 안 함
- void AddCard(SceneCardData card)
- void StartEpisode(EpisodeData ep)   // CollectedCards 비움, SpiritCurrent = SpiritMax,
                                      // Trust = BaseTrust + StartTrustBonus
- void ApplyResult(VerdictResult r)   // moneyDelta가 양수면 MoneyMultiplier 곱함
- void NotifyStatsChanged()           // OnStatsChanged 발생 (Shop 등에서 값을 직접 바꾼 뒤)
- event Action OnStatsChanged, OnSpiritDepleted

GameFlow (static)
- Phase Current
- event Action<Phase> OnPhaseChanged  // 같은 씬 안 패널 전환용 (Result 씬)
- void GoTo(Phase phase)
  Hub → Hub.unity / Request → Request.unity / Explore → Explore.unity /
  Submit·Verdict·Shop → Result.unity (씬 안에서 패널 전환) / Ending → Ending.unity
  이미 그 씬이면 다시 로드하지 않고 OnPhaseChanged만 발생한다.
  새 씬은 Start에서 GameFlow.Current를 읽어 어떤 패널을 열지 정한다.

Judge (static)
- Verdict Evaluate(List<SceneCardData> submitted, EpisodeData ep)
  (C#은 클래스와 같은 이름의 멤버를 금지하므로 Judge.Judge 대신 Judge.Evaluate)
  위에서부터 순서대로 확인한다. Neutral 카드는 어느 쪽에도 세지 않는다.
  1. 제출 0장                      → Unknown
  2. Fake 수 ≥ Fact 수             → False   // TODO(기획): 같을 때 거짓 처리는 임시 규칙
  3. requiredEvidence를 전부 포함  → FactWithEvidence
  4. 그 외                         → Fact

## 규칙 (임시값은 전부 데이터·인스펙터에서 바꿀 수 있게. 하드코딩 금지)
- 소품마다 조회 비용이 다르다.
- 영적능력 0: OnSpiritDepleted만 발생시키고 추가 조회를 막는다. 게임오버 여부는 TODO(기획).
- 제한 시간 종료: 모은 카드를 가지고 Submit으로 강제 이동한다.
- 조작: 클릭, 드래그앤드롭만 쓴다.

## 아트·폰트
- 아트가 아직 없다. 단색 사각형 + 텍스트 라벨로 만들고, Sprite가 들어오면 그대로 바뀌게만 해둔다.
- 화풍: 픽셀아트. 의뢰인-무당 토크 = 큰 초상·디테일 많은 픽셀(데이브 더 다이버 느낌),
  탐색 화면 = 작고 단순한 파스텔 픽셀(오모리 느낌). 둘 다 픽셀 크기·팔레트는 같게 한다.
- 기준 해상도 640×360 (1080p에서 정수 3배). 모든 그림은 이 캔버스 기준 픽셀로 만든다.
  정수 배율 외 확대·축소 금지 (픽셀 크기가 섞이면 안 됨).
- 팔레트: TODO(기획) 32~48색 하나를 정해 전 에셋에 적용.
- Canvas: Canvas Scaler = Scale With Screen Size, Reference Resolution 640×360, Match 0.5, Pixel Perfect 체크.
- 스프라이트 임포트: Filter Mode Point, Compression None, Pixels Per Unit 100. Image는 Set Native Size.
- 한글 TMP 폰트는 _Shared/Fonts (Tools/Jam/Create TMP Fonts, 기본 폰트 Galmuri11 TMP).
  Galmuri11은 Font Size 12의 정수배로 쓴다.
- 래스터 TMP 폰트(Galmuri11·Galmuri11-Condensed·Galmuri7·DungGeunMo)는 한글 완성형 2350자를 미리 구운 Static 아틀라스다.
  Dynamic으로 바꾸지 않는다 (글리프 표만 저장되고 텍스처가 1×1로 저장돼 다시 열면 글자가 깨졌다).
  아틀라스에 없는 글자가 필요하면 Assets/A_Explore/Editor/KoreanCharset.txt에 추가하고 Tools/Jam/Bake Korean Pixel Fonts를 실행한다.

## 에피소드 1 데이터 (A가 에셋으로 생성)
- 의뢰인: (이름 미정), 생년월일: (미정, 임시 "1992년 3월 14일")
- 질문: "남편이 2주 전부터 밤마다 야근이라며 늦게 들어와요. 어제는 통장에서 '김서연'이란
  여자한테 80만 원을 보냈더라고요. 신령님, 제 남편... 바람피우는 걸까요?"
- 사실: 바람이 아니다. 남편이 2주 전 아내가 아끼는 명품 가방에 커피를 쏟아 망가뜨렸고,
  들키기 전에 몰래 복원하려고 '서연 명품 수선실'에 80만 원짜리 특급 수선을 맡긴 뒤
  밤마다 찾아가 매달리고 있었다.
- 제한 시간 90초

| 장소 | 소품 | 장면 | 종류 | 비용 |
|---|---|---|---|---|
| A 집 | 셔츠 | 남편이 립스틱 자국처럼 보이는 것을 급하게 빨고 있다. | Fake | 10 |
| A 집 | 세탁바구니 | 남편의 셔츠 소매에 커피 얼룩이 보인다. 옆에는 2주 전 영수증이 있다. | Fact | 20 |
| A 집 | 남편 서랍 | 넥타이 사이에 리본으로 포장한 여성용 향수 상자가 놓여 있다. | Fake | 10 |
| B 차 | 명품 쇼핑백 | 어두운 카페에서 남편이 한 여성과 마주 앉아 심각한 표정으로 이야기하고 있다. | Fake | 10 |
| B 차 | 내비게이션 | 남편이 초조한 표정으로 운전하고 있다. 화면에 ‘서연…’이라는 글자가 보인다. | Fact | 20 |
| B 차 | 블랙박스 메모리칩 | 조수석에 놓인 흰 가방에 커피가 쏟아지자 남편이 화들짝 놀란다. | Fact(필수) | 30 |
| C 회사 | 남편 모니터 | 모니터 한쪽에 ‘서연 - 8시 전화’라고 쓴 포스트잇이 붙어 있다. | Neutral | 10 |
| C 회사 | 책상 서랍 | 서랍 속 명함에 ‘명품 수선실 대표 김서연’이라고 적혀 있다. | Fact(필수) | 40 |
| C 회사 | 겉옷 주머니 | 겉옷 주머니에서 나온 견적서에 ‘80만 원’이 찍혀 있다. | Fact(필수) | 30 |

requiredEvidence = 블랙박스, 명함, 견적서

판정 대사 (임시)
- FactWithEvidence (복채 +100, 평판 +10, 신뢰도 +20):
  "바람은 무슨. 가방에 커피 쏟아 놓고, 수선집 사장한테 팔십만 원 주고 빌러 다니는 중이여."
- Fact (복채 +60, 평판 +5, 신뢰도 +10):
  "바람은 아니여. 뭘 숨기긴 하는디, 여자 문제는 아녀."
- False (복채 +0, 평판 -10, 신뢰도 -20):
  "…서연이라는 년이 있구먼. 단단히 붙들어야 쓰겄어."
- Unknown (복채 +0, 평판 -5, 신뢰도 -5):
  "…오늘은 신령님이 말씀을 아끼시네."
