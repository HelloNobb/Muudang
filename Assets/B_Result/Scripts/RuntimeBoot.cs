using UnityEngine;

// 소리·영적능력 연출·시연 단축키를 맡는 BRuntime 프리팹을 게임이 켜질 때 하나 만들어 씬을 넘어 유지한다.
// 씬에 따로 놓지 않으므로 다른 사람의 씬을 고칠 필요가 없다.
public static class RuntimeBoot
{
    static GameObject instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        Application.targetFrameRate = 60; // 화면 주사율과 상관없이 초당 60장으로 맞춘다.
        QualitySettings.vSyncCount = 0;
        if (instance != null) return; // Domain Reload를 꺼 두어 static이 남는다. 파괴된 오브젝트는 null과 같다.
        var prefab = Resources.Load<GameObject>("BRuntime");
        if (prefab == null) return;
        instance = Object.Instantiate(prefab);
        instance.name = prefab.name;
        Object.DontDestroyOnLoad(instance);
    }
}
