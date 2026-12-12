using System.Collections;
using System.Linq;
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
        Time.captureDeltaTime = 1f / 60f;
        void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        try
        {
            foreach (var building in buildings)
            {
                building.button.onClick.Invoke();
                yield return null;
                var view = Object.FindAnyObjectByType<LocationView>();
                var ghost = (RectTransform)view.transform.Find("Ghost");
                var popup = view.transform.Find("CardPopup").gameObject;
                var markers = Object.FindObjectsByType<PropMarker>();
                Expect(view.GetComponent<Image>().sprite.name == building.Location.id &&
                    markers.Length == 3 && view.GetComponentInChildren<Button>(true) == null,
                    $"{building.Location.displayName} 배경, 조사 지점 3개, 클릭 버튼 없음");

                // 실제 키 이벤트로 소품 세 곳과 출구까지 이동한다.
                foreach (var marker in markers.Append(null))
                {
                    bool exit = marker == null;
                    Vector2 goal = exit ? ((RectTransform)view.transform.Find("Exit")).anchoredPosition : marker.Position;
                    for (int step = 0; step < 40 && Vector2.Distance(ghost.anchoredPosition, goal) > 25; step++)
                    {
                        var delta = goal - ghost.anchoredPosition;
                        Press(Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                            ? delta.x > 0 ? Key.D : Key.A
                            : delta.y > 0 ? Key.W : Key.S);
                        yield return null;
                    }

                    if (!exit && state.CollectedCards.Count == 0)
                    {
                        state.SpiritCurrent = 5;
                        Press(Key.E);
                        yield return null;
                        Press();
                        yield return null;
                        Expect(!popup.activeSelf && state.SpiritCurrent == 5 && state.CollectedCards.Count == 0, "영적능력 부족 시 차감·획득 없음");
                        state.SpiritCurrent = state.SpiritMax;
                    }
                    int before = state.SpiritCurrent;
                    Press(Key.E);
                    yield return null;
                    Press();
                    yield return null;
                    if (exit) break;
                    var prop = marker.Prop;
                    Expect(popup.activeSelf && before - prop.spiritCost == state.SpiritCurrent && state.CollectedCards.Contains(prop.card) &&
                        popup.transform.Find("Box/Image").GetComponent<Image>().sprite != null && marker.Preview != null, $"{prop.id} E 조사");
                    var start = ghost.anchoredPosition;
                    int remaining = state.SpiritCurrent;
                    Press(Key.W);
                    yield return null;
                    Expect(start == ghost.anchoredPosition, "카드 확인 중 이동 정지");
                    Press(Key.E);
                    yield return null;
                    Press();
                    yield return null;
                    Press(Key.E);
                    yield return null;
                    Press();
                    yield return null;
                    Expect(!popup.activeSelf && state.SpiritCurrent == remaining, "E 닫기 후 중복 차감 없음");
                }
                Expect(!view.gameObject.activeSelf && building.stamp.activeSelf, "출구 복귀 및 조사 완료 도장");
                state.SpiritCurrent = state.SpiritMax;
            }
            Expect(state.CollectedCards.Count == 9, "전체 장면 9장 수집");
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
