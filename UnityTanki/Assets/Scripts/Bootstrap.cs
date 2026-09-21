using UnityEngine;

// Автозапуск: ничего не нужно класть в сцену. Жмёшь Play в любой сцене — игра поднимается сама.
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (Game.I != null) return;
        var go = new GameObject("MiniTanki");
        go.AddComponent<Game>();
    }
}
