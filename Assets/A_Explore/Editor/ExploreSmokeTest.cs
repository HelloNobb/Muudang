using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Explore 씬을 플레이 모드로 단독 실행해 지도·장소·조회·Submit 이동을 자동 점검한다.
// 배치 모드에서는 결과를 종료 코드로 남긴다. 프로젝트 설정의 Domain Reload 끄기에 기대고 있다.
public static class ExploreSmokeTest
{
    const string ScenePath = "Assets/A_Explore/Scenes/Explore.unity";
    const int WaitFrames = 10;

    static int frame;
    static bool submitted;
    static bool passed;
    static readonly StringBuilder report = new StringBuilder();

    // Explore 씬을 열고 플레이 모드에 들어가 점검을 시작한다.
    [MenuItem("Tools/Jam/Smoke Test Explore")]
    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        frame = 0;
        submitted = false;
        passed = true;
        report.Clear();
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    // 몇 프레임 기다린 뒤 조작 점검, Submit 후 다시 기다려 씬 전환을 확인하고 끝낸다.
    static void Tick()
    {
        if (!EditorApplication.isPlaying || ++frame < WaitFrames) return;
        frame = 0;
        if (!submitted)
        {
            CheckExplore();
            submitted = true;
            return;
        }

        Expect(SceneManager.GetActiveScene().name == "Result", "Submit 후 Result 씬 로드");
        EditorApplication.update -= Tick;
        Debug.Log($"[ExploreSmokeTest] {(passed ? "통과" : "실패")}\n{report}");
        if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }

    // 지도 버튼, 장소 열기, 소품 조회, 영적능력 부족, 뒤로 가기, 타이머, 점괘 버튼을 차례로 눌러 본다.
    static void CheckExplore()
    {
        var state = GameState.Instance;
        Expect(state != null && state.CurrentEpisode != null, "단독 실행 시 GameState 생성·에피소드 시작");
        if (state == null) return;

        var locationButtons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Where(button => button.name.StartsWith("LocationButton")).ToList();
        Expect(locationButtons.Count == state.CurrentEpisode.locations.Count, $"지도에 장소 버튼 {locationButtons.Count}개");

        locationButtons.First(button => button.GetComponentInChildren<TMP_Text>().text == "집").onClick.Invoke();
        var view = Object.FindFirstObjectByType<LocationView>();
        Expect(view != null && view.gameObject.activeInHierarchy, "집 클릭 → 장소 화면 열림");

        var props = Object.FindObjectsByType<PropButton>(FindObjectsSortMode.None);
        Expect(props.Length == 3, $"집 소품 버튼 {props.Length}개");
        var shirt = props.First(prop => prop.Prop.id == "shirt");
        int spiritBefore = state.SpiritCurrent;
        shirt.GetComponent<Button>().onClick.Invoke();
        Expect(state.SpiritCurrent == spiritBefore - shirt.Prop.spiritCost, $"셔츠 조회 → 영적능력 {spiritBefore}→{state.SpiritCurrent}");
        Expect(state.CollectedCards.Contains(shirt.Prop.card), "셔츠 카드 획득");
        Expect(view.transform.Find("CardPopup").gameObject.activeSelf, "카드 팝업 표시");
        Expect(!shirt.GetComponent<Button>().interactable, "조회한 소품은 다시 못 누름");

        state.SpiritCurrent = 5; // 부족 상황을 만든다
        var basket = props.First(prop => prop.Prop.id == "laundry_basket");
        basket.GetComponent<Button>().onClick.Invoke();
        Expect(state.SpiritCurrent == 5 && !state.CollectedCards.Contains(basket.Prop.card), "영적능력 부족 → 차감·획득 없음");
        Expect(view.transform.Find("Feedback").GetComponent<TMP_Text>().text == "영적능력이 부족하다", "부족 피드백 표시");

        view.transform.Find("BackButton").GetComponent<Button>().onClick.Invoke();
        Expect(!view.gameObject.activeSelf, "뒤로 가기 → 장소 화면 닫힘");

        string timer = GameObject.Find("Timer").GetComponent<TMP_Text>().text;
        Expect(timer.StartsWith("남은 시간"), $"타이머 표시: {timer}");

        GameObject.Find("SubmitButton").GetComponent<Button>().onClick.Invoke();
        Expect(GameFlow.Current == Phase.Submit, "점괘 내리러 가기 → Phase.Submit");
    }

    // 점검 결과 한 줄을 기록한다.
    static void Expect(bool condition, string what)
    {
        report.AppendLine((condition ? "PASS " : "FAIL ") + what);
        passed &= condition;
    }
}
