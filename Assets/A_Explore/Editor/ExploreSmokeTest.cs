using System.Collections;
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
        new[] { "office", "phone", "monitor", "bin", "cups", "shelf", "!coat_pocket", "!desk_drawer",
            "printer", "desk_drawer", "coat_pocket", "exit" }
    };

    static IEnumerator Steps()
    {
        var state = GameState.Instance;
        var buildings = Object.FindObjectsByType<MapBuilding>();
        Expect(buildings.Length == 3 && buildings.All(b => b.picture.sprite != null), "지도 장소 3곳");
        var focus = InputSystem.settings.editorInputBehaviorInPlayMode;
        var background = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        float previous = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 90f;
        void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        int visited = 0;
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
                Expect(view.GetComponent<Image>().sprite.name == route[0] &&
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
                    if (id == "exit") continue;
                    if (door)
                    {
                        Expect(view.GetComponent<Image>().sprite.name == id, $"{id} 방 진입");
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
                    if (!blocked && !collected) visited++;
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
                    Press(Key.E);
                    yield return null;
                    Press();
                    yield return null;
                    Expect(!popup.activeSelf, "E 닫기");
                }
                Expect(!view.gameObject.activeSelf, "출구로 지도 복귀");
            }
            Expect(visited == 38 && state.CollectedCards.Count == 3 && state.SpiritCurrent == 20, "38곳 관찰과 필수 기억 세 장");
            GameObject.Find("SubmitButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Expect(GameFlow.Current == Phase.Submit && SceneManager.GetActiveScene().name == "Result", "카드 제출 화면 진입");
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
