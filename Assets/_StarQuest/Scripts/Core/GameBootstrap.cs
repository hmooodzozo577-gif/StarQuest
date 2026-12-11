using UnityEngine;

namespace StarQuest.Core
{
    /// <summary>
    /// Guarantees that the persistent services exist before any scene loads,
    /// so every scene can be played directly from the editor (press Play anywhere).
    /// </summary>
    public static class GameBootstrap
    {
        public const string ServicesResourcePath = "StarQuestServices";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureServices()
        {
            // Stable 60 FPS target (vSync where available).
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 60;

            if (ServicesRoot.Instance != null) return;

            var prefab = Resources.Load<GameObject>(ServicesResourcePath);
            if (prefab == null)
            {
                Debug.LogError("[StarQuest] Missing Resources/" + ServicesResourcePath +
                               " prefab. Run Tools > Star Quest > Build Everything.");
                return;
            }

            var instance = Object.Instantiate(prefab);
            instance.name = prefab.name;
        }
    }
}
