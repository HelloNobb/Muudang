using System;
using UnityEngine.SceneManagement;

// Phase 전환과 Phase별 씬 로드를 맡는다.
public static class GameFlow
{
    public static Phase Current { get; private set; } = Phase.Boot;
    public static event Action<Phase> OnPhaseChanged;

    // Phase를 바꾸고, 담당 씬이 다르면 로드한다. 같은 씬이면 이벤트로 패널만 전환하게 한다.
    public static void GoTo(Phase phase)
    {
        Current = phase;
        string sceneName = SceneNameOf(phase);
        if (SceneManager.GetActiveScene().name != sceneName) SceneManager.LoadScene(sceneName);
        OnPhaseChanged?.Invoke(phase);
    }

    // Phase가 속한 씬 이름을 돌려준다.
    static string SceneNameOf(Phase phase)
    {
        switch (phase)
        {
            case Phase.Boot: return "Boot";
            case Phase.Request: return "Request";
            case Phase.Explore: return "Explore";
            case Phase.Ending: return "Ending";
            case Phase.Hub: return "Hub";
            default: return "Result"; // Submit, Verdict, Shop
        }
    }
}
