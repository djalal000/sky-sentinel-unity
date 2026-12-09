using UnityEngine;

namespace SkySentinel
{
    /// <summary>Starts the game automatically after the (empty) scene loads.</summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Object.FindAnyObjectByType<Game>() != null) return;
            var go = new GameObject("SkySentinel");
            go.AddComponent<Game>();
        }
    }
}
