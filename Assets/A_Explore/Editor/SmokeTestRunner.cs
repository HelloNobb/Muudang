using System;
using System.Collections;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 플레이 모드 자동 점검 공용 실행기: 씬을 열고 플레이에 들어가 점검 단계를 진행한 뒤 결과를 로그로 남긴다.
// 단계는 yield 한 번마다 몇 프레임 쉰다. 배치 모드에서는 결과를 종료 코드로 남긴다. Domain Reload 끄기 설정에 기대고 있다.
public static class SmokeTestRunner
{
    const int FramesPerStep = 10;

    static string title;
    static Func<IEnumerator> makeSteps;
    static IEnumerator steps;
    static int waitFrames;
    static bool passed;
    static readonly StringBuilder report = new StringBuilder();

    // 씬을 열고 플레이 모드에 들어가 점검을 시작한다.
    public static void Run(string testTitle, string scenePath, Func<IEnumerator> stepsFactory)
    {
        title = testTitle;
        makeSteps = stepsFactory;
        steps = null;
        waitFrames = FramesPerStep;
        passed = true;
        report.Clear();
        EditorSceneManager.OpenScene(scenePath);
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode) return;
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    // 점검 결과 한 줄을 기록한다.
    public static void Expect(bool condition, string what)
    {
        report.AppendLine((condition ? "PASS " : "FAIL ") + what);
        passed &= condition;
    }

    // 플레이 중 몇 프레임마다 단계를 하나씩 진행하고, 단계가 끝나면 결과를 남기고 종료한다.
    static void Tick()
    {
        if (!EditorApplication.isPlaying || --waitFrames > 0) return;
        waitFrames = FramesPerStep;
        steps ??= makeSteps();

        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception exception)
        {
            Expect(false, $"예외: {exception}");
            more = false;
        }
        if (more) return;

        EditorApplication.update -= Tick;
        Debug.Log($"[{title}] {(passed ? "통과" : "실패")}\n{report}");
        if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }
}
