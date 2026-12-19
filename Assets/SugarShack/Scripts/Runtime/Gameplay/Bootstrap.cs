using UnityEngine;

namespace SugarShack
{
    /// <summary>
    /// Starts the game in whatever scene is open, so pressing Play always works.
    /// The whole prototype world is built in code by <see cref="GameManager"/>.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (GameManager.Instance != null) return;
            new GameObject("Sugar Shack Game").AddComponent<GameManager>();
        }
    }
}
