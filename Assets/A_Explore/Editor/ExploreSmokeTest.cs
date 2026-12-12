using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SmokeTestRunner;

// Explore 씬을 단독 실행해 지도·장소·조회·Submit 이동을 자동 점검한다.
public static class ExploreSmokeTest
{
    // 메뉴·배치 모드 진입점.
    [MenuItem("Tools/Jam/Smoke Test Explore")]
    public static void Run()
    {
        SmokeTestRunner.Run("ExploreSmokeTest", "Assets/A_Explore/Scenes/Explore.unity", Steps);
    }

    // 지도 버튼, 장소 열기, 소품 조회, 영적능력 부족, 뒤로 가기, 타이머, 점괘 버튼을 차례로 눌러 본다.
    static IEnumerator Steps()
    {
        var state = GameState.Instance;
        Expect(state != null && state.CurrentEpisode != null, "단독 실행 시 GameState 생성·에피소드 시작");
        if (state == null) yield break;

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
        yield return null;
        Expect(SceneManager.GetActiveScene().name == "Result", "Submit 후 Result 씬 로드");
    }
}
