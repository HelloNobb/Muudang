using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SmokeTestRunner;

public static class ExploreSmokeTest
{
    [MenuItem("Tools/Jam/Smoke Test Explore")]
    public static void Run()
    {
        SmokeTestRunner.Run("ExploreSmokeTest", "Assets/A_Explore/Scenes/Explore.unity", Steps);
    }

    // 일부러 다른 방부터 찾고, 잠긴 단서를 다시 확인한다.
    static readonly string[][] Routes =
    {
        new[] { "car", "!blackbox", "exit" },
        new[] { "home", "photo", "shoes", "sofa", "mug", "coffee", "fridge",
            "bedroom", "wardrobe", "vanity", "husband_drawer", "bed", "diary", "lamp", "exit",
            "laundry", "!laundry_basket", "exit",
            "bath", "sink", "mirror", "medicine", "duck", "shirt", "exit",
            "laundry", "washer", "line", "detergent", "sewing", "slip", "laundry_basket", "exit", "exit" },
        new[] { "car", "cup", "keys", "umbrella", "parking", "shopping_bag", "navigation", "blackbox", "blackbox", "exit" },
        new[] { "office", "phone", "monitor", "cups", "shelf", "!coat_pocket", "!desk_drawer",
            "copyroom", "printer", "exit",
            "desk_drawer", "desk_drawer",
            "copyroom", "printer", "bin", "exit",
            "coat_pocket", "coat_pocket", "exit" }
    };

    static IEnumerator Steps()
    {
        var state = GameState.Instance;
        var buildings = Object.FindObjectsByType<MapBuilding>();
        Expect(buildings.Length == 3 && buildings.All(b => b.picture.sprite != null), "지도 장소 3곳");
        var submit = GameObject.Find("SubmitButton").GetComponent<Button>();
        var label = submit.GetComponentInChildren<TMP_Text>();
        string initial = label.text;
        submit.onClick.Invoke();
        yield return null;
        Expect(submit != null && label.text == "장면 없이 가기", "0장으로 떠나기 전 지도에서 확인");
        var focus = InputSystem.settings.editorInputBehaviorInPlayMode;
        var background = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        float previous = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 90f;
        void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        var visited = new HashSet<string>();
        try
        {
            foreach (var route in Routes)
            {
                buildings.First(b => b.Location.id == route[0]).button.onClick.Invoke();
                yield return null;
                var view = Object.FindAnyObjectByType<LocationView>();
                var ghost = (RectTransform)view.transform.Find("Ghost");
                var popup = view.transform.Find("CardPopup").gameObject;
                var description = popup.transform.Find("Box/Description").GetComponent<TMP_Text>();
                var exitText = view.transform.Find("Exit/Text").GetComponent<TMP_Text>();
                Expect(view.GetComponent<Image>().sprite.name == route[0] &&
                    exitText.text == "지도로 [E]" &&
                    view.GetComponentInChildren<Button>(true) == null, $"{route[0]} 배경과 키보드 조작");

                foreach (var target in route.Skip(1))
                {
                    bool blocked = target.StartsWith("!");
                    string id = target.TrimStart('!');
                    var marker = id == "exit" ? null : Object.FindObjectsByType<PropMarker>().Single(m => m.Clue.id == id);
                    var goal = marker == null ? ((RectTransform)view.transform.Find("Exit")).anchoredPosition : marker.Position;
                    for (int step = 0; step < 55 && Vector2.Distance(ghost.anchoredPosition, goal) > 17; step++)
                    {
                        var delta = goal - ghost.anchoredPosition;
                        Press(Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                            ? delta.x > 0 ? Key.D : Key.A
                            : delta.y > 0 ? Key.W : Key.S);
                        yield return null;
                    }
                    bool door = marker != null && marker.Clue.door;
                    int before = state.SpiritCurrent;
                    Press(Key.E);
                    yield return null;
                    Press();
                    yield return null;
                    if (id == "exit")
                    {
                        if (view.gameObject.activeSelf)
                            Expect(view.GetComponent<Image>().sprite.name == route[0] && exitText.text == "지도로 [E]", $"{route[0]} 복귀");
                        continue;
                    }
                    if (door)
                    {
                        string expectedExit = route[0] == "office" ? "사무실로 [E]" : "거실로 [E]";
                        Expect(view.GetComponent<Image>().sprite.name == id && exitText.text == expectedExit, $"{id} 방 진입과 복귀 문구");
                        continue;
                    }

                    var prop = marker.Prop;
                    bool collected = prop != null && state.CollectedCards.Contains(prop.card);
                    if (!blocked && !collected && !string.IsNullOrEmpty(marker.Clue.question))
                    {
                        Expect(description.text == marker.Clue.question, $"{id} 단서 선택");
                        Press(Key.D);
                        yield return null;
                        Press(Key.E);
                        yield return null;
                        Expect(description.text == marker.Clue.retry && state.SpiritCurrent == before, "오답은 비용 없이 다시 시도");
                        int answer = id == "blackbox" ? 2 : 3;
                        for (int i = 1; i < answer; i++)
                        {
                            Press();
                            yield return null;
                            Press(Key.D);
                            yield return null;
                        }
                        Press(Key.E);
                        yield return null;
                        Press();
                        yield return null;
                    }
                    string expected = blocked ? marker.Clue.blocked : collected ? prop.card.description : marker.Clue.observation;
                    Expect(popup.activeSelf && description.text == expected && state.SpiritCurrent == before, $"{id} 무료 관찰");
                    bool firstVisit = !blocked && !collected && visited.Add(id);
                    if (!blocked && !collected && prop != null && state.CurrentEpisode.requiredEvidence.Contains(prop.card))
                    {
                        var start = ghost.anchoredPosition;
                        Press(Key.D);
                        yield return null;
                        Expect(start == ghost.anchoredPosition, "선택 중 이동 정지");
                        Press(Key.E);
                        yield return null;
                        Press();
                        yield return null;
                        int cost = prop.spiritCost - (id == "desk_drawer" ? 0 : 10);
                        Expect(popup.activeSelf && state.CollectedCards.Contains(prop.card) &&
                            before - state.SpiritCurrent == cost && description.text == prop.card.description, $"{id} 기억 획득 및 비용");
                    }
                    if (firstVisit && id == "printer")
                        Expect(view.Lead().Contains("사무실 서류함"), "복합기 관찰 후 수첩 갱신");
                    if (firstVisit && id == "desk_drawer")
                        Expect(view.Lead().Contains("겉옷"), "서류함 관찰 후 수첩 갱신");
                    if (firstVisit && id == "coat_pocket")
                        Expect(view.Lead().Contains("제출은 세 장까지"), "겉옷 관찰 후 수첩 갱신");
                    Press(Key.E);
                    yield return null;
                    Press();
                    yield return null;
                    Expect(!popup.activeSelf, "E 닫기");
                }
                Expect(!view.gameObject.activeSelf, "출구로 지도 복귀");
                Expect(label.text == initial, "탐색 후 빈 제출 확인 초기화");
                var journal = GameObject.Find("Journal/Text").GetComponent<TMP_Text>();
                Expect(journal.text.Contains(view.Lead()), $"{route[0]} 후 조사 수첩 갱신");
                if (route[0] == "car" && state.CollectedCards.Count == 1)
                    Expect(journal.text.Contains("복사실"), "복사실 조사 수첩 안내");
            }
            Expect(visited.Count == 38 && state.CollectedCards.Count == 3 && state.SpiritCurrent == 20, "38곳 관찰과 필수 기억 세 장");
            submit.onClick.Invoke();
            yield return null;
            Expect(GameFlow.Current == Phase.Submit && SceneManager.GetActiveScene().name == "Result", "카드 제출 화면 진입");
            var cards = Object.FindObjectsByType<DraggableCard>();
            Expect(cards.Length == 3 && cards.All(c => c.image.sprite != null &&
                (c.image.sprite == c.Data.image || c.image.sprite.name == c.Data.id)), "탐색한 기억과 같은 제출 카드 그림");
        }
        finally
        {
            Time.captureDeltaTime = previous;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = focus;
            InputSystem.settings.backgroundBehavior = background;
        }
    }
}
