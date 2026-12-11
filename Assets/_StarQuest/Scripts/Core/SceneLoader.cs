using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StarQuest.Core
{
    /// <summary>
    /// Loads scenes with a short fade-to-black transition. Lives on the persistent
    /// services object, so transitions survive the scene change.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        [SerializeField] private CanvasGroup fadeOverlay;
        [SerializeField, Min(0f)] private float fadeDuration = 0.35f;

        public bool IsLoading { get; private set; }

        /// <summary>Raised after a new scene finished loading and the fade-in started.</summary>
        public event Action<string> SceneLoaded;

        private void Awake()
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
            }
        }

        public void Load(string sceneName)
        {
            if (IsLoading) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        /// <summary>Reloads the active scene (used by Restart Level / Restart from Checkpoint).</summary>
        public void ReloadActiveScene()
        {
            Load(SceneManager.GetActiveScene().name);
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            IsLoading = true;
            if (fadeOverlay != null) fadeOverlay.blocksRaycasts = true;

            yield return Fade(0f, 1f);

            // Gameplay may have been paused when the player chose a menu option.
            Time.timeScale = 1f;

            var op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;

            SceneLoaded?.Invoke(sceneName);
            yield return Fade(1f, 0f);

            if (fadeOverlay != null) fadeOverlay.blocksRaycasts = false;
            IsLoading = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            if (fadeOverlay == null || fadeDuration <= 0f) yield break;
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / fadeDuration));
                yield return null;
            }
            fadeOverlay.alpha = to;
        }
    }
}
