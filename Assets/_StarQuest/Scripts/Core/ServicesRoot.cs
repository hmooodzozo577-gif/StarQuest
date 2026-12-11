using StarQuest.Audio;
using StarQuest.Localization;
using StarQuest.SaveSystem;
using UnityEngine;

namespace StarQuest.Core
{
    /// <summary>
    /// Root of the persistent services prefab (Resources/StarQuestServices).
    /// Initializes the services in a fixed order: settings -> localization -> audio -> scenes.
    /// </summary>
    public class ServicesRoot : MonoBehaviour
    {
        [SerializeField] private SettingsManager settings;
        [SerializeField] private LocalizationManager localization;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private SceneLoader sceneLoader;

        public static ServicesRoot Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (settings == null) settings = GetComponentInChildren<SettingsManager>(true);
            if (localization == null) localization = GetComponentInChildren<LocalizationManager>(true);
            if (audioManager == null) audioManager = GetComponentInChildren<AudioManager>(true);
            if (sceneLoader == null) sceneLoader = GetComponentInChildren<SceneLoader>(true);

            settings.Initialize();
            GameServices.Settings = settings;

            localization.Initialize(settings);
            GameServices.Localization = localization;

            audioManager.Initialize(settings);
            GameServices.Audio = audioManager;

            GameServices.Scenes = sceneLoader;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            GameServices.Settings = null;
            GameServices.Localization = null;
            GameServices.Audio = null;
            GameServices.Scenes = null;
        }
    }
}
