# 무우당(Muudang) 연출·추리 폴리싱 백로그 (항목 2·4)

> 2026-12-13 기준 적용 완료된 항목(① 방·지도 환경 파티클 `ExploreAmbience`, ③ 탐색 UI 다이어트) 이후, 사운드·`SpiritToll`·`EndingScreen`(`ssyy3034/b-result-ending`) 병합 뒤 이어서 구현할 2가지 폴리싱 스펙입니다.

---

## 항목 2. 유령 이동 손맛 & 팝업 이징 (Juice)

정지된 배경 위에서 스티커가 직선으로 미끄러지고 팝업이 0프레임으로 번쩍이는 "플래시게임 느낌"을 없애기 위한 모션 폴리싱입니다.

### 2-1. 유령 이동 감각 보강 (`Assets/A_Explore/Scripts/LocationView.cs`)
- **가속 / 감속 (관성)**:
  - 현재 `position += direction.normalized * (speed * Time.deltaTime)`의 즉각 등속 이동을 `velocity` 보간(`Vector2.MoveTowards` 또는 지수 감쇠 `1 - Mathf.Exp(-14f * Time.deltaTime)`)으로 교체.
  - 정지 시 0.08초 내 부드럽게 감속해 유령이 허공에 떠서 멈추는 무게감을 부여.
  - **스모크 테스트 주의**: `ExploreSmokeTest`가 55스텝(`Time.captureDeltaTime = 1/90`, 10프레임/스텝) 안에 목표에 도달해야 하므로 가속 계수는 충분히 빠르게(예: `accel = 18f`, `decel = 14f`) 유지.
- **이동 기울기 (Tilt)**:
  - 수평 속도(`velocity.x`)에 비례해 유령 `Body`를 진행 방향으로 최대 `±6°` 부드럽게 회전(`Mathf.LerpAngle`).
- **바닥 타원 그림자**:
  - `Ghost` 아래(`y = -22`)에 어두운 반투명 픽셀 타원(`#251B35`, 알파 0.35, `20×6px`) 추가. `FloatBob`이 위아래로 움직일 때 그림자는 바닥에 고정하거나 1px만 미세 축소해 공간감 확보.
- **청록 영기 잔상 (Ghost Trail)**:
  - 이동 중 `0.07초` 간격으로 풀링된 잔상 `Image` 3~4개에 현재 유령 스프라이트·위치·좌우 반전을 찍고 `#9FD9D6`(알파 `0.38 → 0`, `0.22초`)으로 페이드 아웃.
  - 반드시 `PropArea` 뒤 / `Ghost` 바로 아래 레이어에 두고 `raycastTarget = false`.
  - `Button` 컴포넌트 금지 (`ExploreSmokeTest`가 `LocationView` 하위 `Button == null` 검증).

### 2-2. 팝업·미리보기 부드러운 등장 이징
- **대상**:
  - `LocationView.cs` — `CardPopup` (`Box`)
  - `SubmitPanel.cs` — `HoverPreview`, `Detail`
- **연출**:
  - 열릴 때 `CanvasGroup.alpha` `0 → 1`, 위치 `basePos + (0, -6) → basePos`를 `0.12초` `easeOutCubic`으로 보간 (정수 픽셀 스냅 `Mathf.Round`).
  - **스모크 테스트 주의**: 상태 전환(`cardPopup.SetActive(true)`, `description.text` 설정, 입력 수신)은 **0프레임에 즉시 완료**하고, 시각적 알파/위치 보간만 비차단으로 재생해 `ExploreSmokeTest`와 100% 호환 유지.

---

## 항목 4. 단서 연결 토스트 & 판정 카드 정체 복기

이미 구현된 집↔차↔회사 단서 연결 구조와 Fact/Fake 판정 로직을 플레이어에게 강렬하게 체감시키기 위한 피드백 연출입니다.

### 4-1. 탐색 중 "단서 연결 · 할인 해금" 토스트 알림 (`Assets/A_Explore/Scripts/LocationView.cs`)
- **트리거 조건**: `OfferMemory()`에서 `seen.Add(clue.id)`가 `true`(최초 관찰)일 때, 해당 단서가 다른 단서를 해금하거나 기억 비용을 할인해 주면 화면 상단(`y = 116`, `plate_dark` 9분할, 비차단)에 2.4초짜리 토스트 표시 후 페이드 아웃.
- **대상 단서 매핑 (에피소드 1 기준)**:
  | 최초 관찰 단서 ID | 토스트 문구 |
  |---|---|
  | `photo` | `새 실마리! 안방 옷장 위칸 확인 가능` |
  | `wardrobe` | `단서 연결! 차 블랙박스 영적비용 -10` |
  | `shirt` | `새 실마리! 세탁실 바구니에서 짝 찾기` |
  | `laundry_basket` | `새 실마리! 차 블랙박스 날짜 확인 완료` |
  | `printer` | `새 실마리! 사무실 왼쪽 서류함 확인 가능` |
  | `bin` | `단서 연결! 사무실 겉옷 영적비용 -10` |
  | `desk_drawer` | `새 실마리! 사무실 겉옷 주머니 확인 가능` |
- **체크사항**:
  - `KoreanCharset.txt` 누락 글리프 검증 필수 (Static TMP 폰트).
  - `ExploreScreen`의 `SpiritDepletedBanner`와 겹치지 않게 `y` 위치(`116` vs `92`) 또는 우선순위 정리.
  - 사운드 연동 시 `GameAudio.Play("clue_link")` 같은 맑은 차임 효과음 1회 재생.

### 4-2. 판정 화면 "제출 카드 정체 공개(Fact / Fake 복기)" & 판정 인장 (`Assets/B_Result/Scripts/VerdictPanel.cs`, `Assets/B_Result/Editor/BSceneBuilder.cs`)
- **목적**: 추리 게임의 핵심 카타르시스("내가 낸 3장 중 무엇이 진실이고 무엇이 함정이었는가")를 시각화하고 재도전 욕구 유발.
- **병합 전제**: `ssyy3034/b-result-ending`의 `VerdictPanel.cs`(`VerdictPanel.Last`, `GameAudio`) 병합 이후 작업.
- **연출 흐름 (`VerdictPanel.Play`)**:
  1. **판정 인장(도장) 연출** (무당 점괘 첫 대사 직전 또는 결과 리포트 진입 시):
     - `Verdict.FactWithEvidence` → `대박 적중` (금색 `#FFD37A` + 붉은 인장 테두리)
     - `Verdict.Fact` → `반쯤 적중` (청록 `#9FD9D6`)
     - `Verdict.False` → `헛짚음` (홍색 `#E2566B`)
     - `Verdict.Unknown` → `침묵` (라벤더 `#8D6F96`)
     - `1.6x → 1.0x` 0.14초 스탬프 낙하 + 2px 화면 미세 진동 + 도장 효과음(`GameAudio.Play(...)`).
  2. **결과 리포트 내 제출 카드 복기 영역**:
     - 기존 `Result` 박스(복채·평판·신뢰도 카운트업) 아래 또는 옆에 `submitPanel.Submitted` 카드 1~3장을 축소 카드(`card_frame` 기반)로 나란히 배치.
     - 0.25초 간격으로 카드마다 정체 스탬프 공개:
       - `CardType.Fact` → `<color=#9FD9D6>진실</color>` (필수 증거 `requiredEvidence` 포함 시 `핵심 진실`)
       - `CardType.Fake` → `<color=#E2566B>함정</color>`
       - `CardType.Neutral` → `<color=#B8A9C9>무관</color>`
     - 0장 제출(`Unknown`) 시에는 `"제출한 장면 없음"` 안내 1줄 표시.
- **레이아웃 주의**:
  - 640×360 기준 `Result` 패널 높이를 살짝 위로 올리고(`y = 148..268`), 그 아래(`y = 92..142`)에 카드 복기 행, 최하단(`y = 54`)에 `NextButton` 배치해 HUD(`y = 336..360`) 및 버튼과 겹치지 않게 검증.
