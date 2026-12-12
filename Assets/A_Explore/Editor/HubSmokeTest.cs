using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SmokeTestRunner;

// Hub 씬을 단독 실행해 손님 줄, 의뢰받기, 손님 입장, 비주얼노벨 대화, 질문, Explore 이동을 자동 점검한다.
public static class HubSmokeTest
{
    const float WalkTimeoutSeconds = 10f;

    // 메뉴·배치 모드 진입점.
    [MenuItem("Tools/Jam/Smoke Test Hub")]
    public static void Run()
    {
        SmokeTestRunner.Run("HubSmokeTest", "Assets/A_Explore/Scenes/Hub.unity", Steps);
    }

    // 줄 선 손님 수를 확인하고 의뢰받기를 눌러 손님이 걸어간 뒤 Request 씬이 열리는지 본다.
    static IEnumerator Steps()
    {
        var state = GameState.Instance;
        Expect(state != null && state.CurrentEpisode != null, "단독 실행 시 GameState 생성·에피소드 시작");
        if (state == null) yield break;

        Expect(FindCustomers().Length == 1, $"평판 {state.Reputation} → 줄 선 손님 {FindCustomers().Length}명 (최소 1명)");

        state.Reputation = 30; // 평판을 올리고 씬을 다시 연다
        SceneManager.LoadScene("Hub");
        float reloadDeadline = Time.realtimeSinceStartup + WalkTimeoutSeconds;
        while (FindCustomers().Length < 2 && Time.realtimeSinceStartup < reloadDeadline) yield return null;
        var customers = FindCustomers();
        Expect(customers.Length == 4, $"평판 30 → 줄 선 손님 {customers.Length}명 (1 + 30/10)");

        var front = customers.OrderBy(customer => customer.rectTransform.anchoredPosition.y).First().rectTransform; // 맨 앞 = 가장 아래
        Vector2 start = front.anchoredPosition;
        GameObject.Find("RequestButton").GetComponent<Button>().onClick.Invoke();
        float moveDeadline = Time.realtimeSinceStartup + WalkTimeoutSeconds;
        while (front.anchoredPosition == start && Time.realtimeSinceStartup < moveDeadline) yield return null;
        Expect(front.anchoredPosition != start, $"의뢰받기 → 손님이 걷기 시작 {start}→{front.anchoredPosition}");

        var dialogue = Object.FindFirstObjectByType<VisualNovelDialogue>(FindObjectsInactive.Include);
        float deadline = Time.realtimeSinceStartup + WalkTimeoutSeconds;
        while (!dialogue.gameObject.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
        Expect(dialogue.gameObject.activeSelf, "손님이 방석에 도착 → 의뢰 대화 시작");

        var body = dialogue.transform.Find("Box/Body").GetComponent<TMP_Text>();
        var left = dialogue.transform.Find("LeftPortrait").GetComponent<Image>();
        var right = dialogue.transform.Find("RightPortrait").GetComponent<Image>();
        Expect(body.maxVisibleCharacters < body.text.Length, $"타이핑 중: {body.maxVisibleCharacters}/{body.text.Length}자");
        Expect(right.enabled && right.color == Color.white, "첫 줄 무당 → 오른쪽 초상화");

        Click(dialogue.gameObject); // 타이핑 건너뛰기
        Expect(body.maxVisibleCharacters == body.text.Length, "클릭 → 줄 전체 표시");
        Click(dialogue.gameObject); // 다음 줄(의뢰인)
        Expect(left.enabled && left.color == Color.white && right.color != Color.white, "의뢰인 → 왼쪽 초상화 밝게, 무당 어둡게");

        var question = GameObject.Find("Canvas").transform.Find("Question").gameObject;
        for (int i = 0; i < 20 && !question.activeSelf; i++) Click(dialogue.gameObject);
        Expect(question.activeSelf && !dialogue.gameObject.activeSelf, "대사 끝 → 질문 표시");

        state.SpiritCurrent = 1;
        question.transform.Find("MapButton").GetComponent<Button>().onClick.Invoke();
        deadline = Time.realtimeSinceStartup + WalkTimeoutSeconds;
        while (SceneManager.GetActiveScene().name != "Explore" && Time.realtimeSinceStartup < deadline) yield return null;
        Expect(SceneManager.GetActiveScene().name == "Explore" && state.SpiritCurrent == state.SpiritMax, "지도 펼치기 → 에피소드 시작, Explore 씬 로드");
    }

    // 화면을 마우스로 한 번 클릭한 것처럼 클릭 이벤트를 보낸다.
    static void Click(GameObject target)
    {
        ExecuteEvents.Execute(target, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
    }

    // 줄 선 손님 이미지를 모두 찾는다.
    static Image[] FindCustomers()
    {
        return Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Where(image => image.name.StartsWith("Customer")).ToArray();
    }
}
