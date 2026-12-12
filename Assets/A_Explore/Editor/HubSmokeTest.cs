using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SmokeTestRunner;

// Hub 씬을 단독 실행해 손님 줄, 의뢰받기, 손님 입장, 무당 시점 대화, 생년월일 쪽지, Explore 이동을 자동 점검한다.
public static class HubSmokeTest
{
    const float WalkTimeoutSeconds = 15f;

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

        var front = customers.OrderBy(customer => customer.rectTransform.anchoredPosition.x).First().rectTransform; // 맨 앞 = 문 앞(가장 왼쪽)
        Vector2 start = front.anchoredPosition;
        GameObject.Find("RequestButton").GetComponent<Button>().onClick.Invoke();
        float moveDeadline = Time.realtimeSinceStartup + WalkTimeoutSeconds;
        while (front.anchoredPosition == start && Time.realtimeSinceStartup < moveDeadline) yield return null;
        Expect(front.anchoredPosition != start, $"의뢰받기 → 손님이 걷기 시작 {start}→{front.anchoredPosition}");

        var dialogue = Object.FindFirstObjectByType<TypingDialogue>(FindObjectsInactive.Include);
        float deadline = Time.realtimeSinceStartup + WalkTimeoutSeconds;
        while (!dialogue.gameObject.activeInHierarchy && Time.realtimeSinceStartup < deadline) yield return null;
        Expect(dialogue.gameObject.activeInHierarchy, "손님 도착 → 페이드 → 무당 시점 화면에서 의뢰 대화 시작");

        var body = dialogue.transform.Find("Box/Body").GetComponent<TMP_Text>();
        var face = dialogue.transform.Find("Box/Face").GetComponent<Image>();
        Expect(face.enabled && face.sprite.name == "face_shaman", $"첫 줄 무당 → 대사창 얼굴 {face.sprite?.name}");

        if (body.maxVisibleCharacters < body.text.Length) Click(dialogue.gameObject); // 첫 줄 타이핑이 남았으면 건너뛰기
        Click(dialogue.gameObject); // 다음 줄(의뢰인)
        Expect(face.sprite.name == "face_client", $"의뢰인 줄 → 대사창 얼굴 {face.sprite?.name}");
        Expect(body.maxVisibleCharacters < body.text.Length, $"새 줄은 타이핑으로 시작: {body.maxVisibleCharacters}/{body.text.Length}자");
        Click(dialogue.gameObject); // 타이핑 건너뛰기
        Expect(body.maxVisibleCharacters == body.text.Length, "타이핑 중 클릭 → 줄 전체 표시");

        var note = GameObject.Find("RequestView").transform.Find("Note").gameObject;
        for (int i = 0; i < 20 && dialogue.gameObject.activeSelf; i++) Click(dialogue.gameObject);
        deadline = Time.realtimeSinceStartup + WalkTimeoutSeconds;
        while (!note.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
        Expect(note.activeSelf && note.GetComponentInChildren<TMP_Text>().text.Contains(state.CurrentEpisode.birthDate), "대사 끝 → 생년월일 쪽지 표시");

        state.SpiritCurrent = 1;
        deadline = Time.realtimeSinceStartup + WalkTimeoutSeconds;
        while (SceneManager.GetActiveScene().name != "Explore" && Time.realtimeSinceStartup < deadline) yield return null;
        Expect(SceneManager.GetActiveScene().name == "Explore" && state.SpiritCurrent == state.SpiritMax, "유령 흡수·페이드 → 에피소드 시작, Explore 씬 로드");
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
