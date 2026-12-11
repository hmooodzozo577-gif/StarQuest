using StarQuest.Core;
using UnityEngine;

namespace StarQuest.UI
{
    /// <summary>Splash screen: animated logo, then automatically opens the main menu.</summary>
    public class SplashController : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float duration = 2.8f;
        [SerializeField] private CanvasGroup logoGroup;
        [SerializeField] private RectTransform logo;
        [SerializeField, Min(0f)] private float minimumBeforeSkip = 0.6f;

        private float _start;
        private bool _leaving;

        private void Start()
        {
            _start = Time.unscaledTime;
        }

        private void Update()
        {
            float t = Time.unscaledTime - _start;
            if (logoGroup != null) logoGroup.alpha = Mathf.Clamp01(t / 0.6f);
            if (logo != null)
            {
                float s = Mathf.Lerp(0.85f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.8f), 3f));
                logo.localScale = new Vector3(s, s, 1f);
            }

            bool skip = t > minimumBeforeSkip && (Input.anyKeyDown);
            if (!_leaving && (t >= duration || skip)) Leave();
        }

        private void Leave()
        {
            _leaving = true;
            if (GameServices.Scenes != null) GameServices.Scenes.Load(SceneNames.MainMenu);
            else UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.MainMenu);
        }
    }
}
