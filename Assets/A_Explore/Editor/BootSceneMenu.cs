using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Boot 씬에 BootLoader를 배치·연결하고 Build Settings 씬 목록을 맞춘다.
public static class BootSceneMenu
{
    const string BootScenePath = "Assets/A_Explore/Scenes/Boot.unity";
    const string HubScenePath = "Assets/A_Explore/Scenes/Hub.unity";
    const string ExploreScenePath = "Assets/A_Explore/Scenes/Explore.unity";
    const string GameStatePrefabPath = "Assets/A_Explore/Prefab/GameState.prefab";

    // 다시 눌러도 BootLoader를 중복 생성하지 않고 값만 다시 연결한다.
    [MenuItem("Tools/Jam/Setup Boot Scene")]
    public static void SetupBootScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(BootScenePath);

        var bootLoader = Object.FindFirstObjectByType<BootLoader>();
        if (bootLoader == null) bootLoader = new GameObject("BootLoader").AddComponent<BootLoader>();

        var serialized = new SerializedObject(bootLoader);
        serialized.FindProperty("gameStatePrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameState>(GameStatePrefabPath);
        serialized.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(scene);
        SetBuildScenes();
        Debug.Log("Boot 씬 세팅 완료");
    }

    // B의 시작화면(Title), Boot, Hub, Explore를 앞에 두고 나머지 등록 씬은 뒤에 유지한다. SampleScene은 뺀다.
    static void SetBuildScenes()
    {
        var scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(BTitleBuilder.ScenePath, true),
            new EditorBuildSettingsScene(BootScenePath, true),
            new EditorBuildSettingsScene(HubScenePath, true),
            new EditorBuildSettingsScene(ExploreScenePath, true),
        };
        foreach (var existing in EditorBuildSettings.scenes)
        {
            if (existing.path == BTitleBuilder.ScenePath || existing.path == BootScenePath || existing.path == HubScenePath || existing.path == ExploreScenePath) continue;
            if (existing.path.EndsWith("SampleScene.unity")) continue;
            scenes.Add(existing);
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
