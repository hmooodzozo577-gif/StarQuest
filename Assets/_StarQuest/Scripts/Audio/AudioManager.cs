using System.Collections;
using System.Collections.Generic;
using StarQuest.SaveSystem;
using UnityEngine;

namespace StarQuest.Audio
{
    /// <summary>
    /// Plays music (with cross-fades, never two tracks at once) and sound effects
    /// (small pool of sources). Lives on the persistent services object, so music keeps
    /// playing across scene changes. Volumes follow the player's settings.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioLibrary library;
        [SerializeField, Min(1)] private int sfxVoices = 10;
        [SerializeField, Min(0f)] private float defaultMusicFade = 1.0f;

        private AudioSource[] _musicSources;
        private int _activeMusic;
        private AudioSource[] _sfxSources;
        private int _nextSfx;
        private SettingsManager _settings;
        private MusicId _currentMusic = MusicId.None;
        private float _currentMusicBaseVolume = 1f;
        private float _musicDuck = 1f;
        private Coroutine _fadeRoutine;
        private readonly Dictionary<SoundId, float> _lastPlayed = new Dictionary<SoundId, float>();

        public MusicId CurrentMusic => _currentMusic;
        public AudioLibrary Library => library;

        /// <summary>
        /// Optional listener for every music/sound event ("music,clip,volume,loop,fade" or
        /// "sfx,clip,volume,pitch,"). Used only by the gameplay video recorder to rebuild the soundtrack.
        /// </summary>
        public static System.Action<string> EventSink;

        private static string F(float v) => v.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Number of sound effects started since launch (used by automated tests).</summary>
        public int SfxPlayCount { get; private set; }
        public SoundId LastSound { get; private set; }

        public void Initialize(SettingsManager settings)
        {
            _settings = settings;

            _musicSources = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = true;
                src.ignoreListenerPause = true;
                src.priority = 0;
                _musicSources[i] = src;
            }

            _sfxSources = new AudioSource[sfxVoices];
            for (int i = 0; i < sfxVoices; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.ignoreListenerPause = true;
                _sfxSources[i] = src;
            }

            if (_settings != null) _settings.VolumesChanged += ApplyVolumes;
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (_settings != null) _settings.VolumesChanged -= ApplyVolumes;
        }

        /// <summary>Perceptual curve: slider 0..1 -> amplitude.</summary>
        private static float ToAmplitude(float slider) => slider * slider;

        private float MusicVolumeSetting => _settings != null ? ToAmplitude(_settings.MusicVolume) : 0.5f;
        private float SfxVolumeSetting => _settings != null ? ToAmplitude(_settings.SfxVolume) : 0.6f;

        private void ApplyVolumes()
        {
            if (_musicSources == null) return;
            if (_fadeRoutine == null)
            {
                _musicSources[_activeMusic].volume = _currentMusicBaseVolume * MusicVolumeSetting * _musicDuck;
            }
        }

        /// <summary>Lowers the music (e.g. while paused) without changing the user setting.</summary>
        public void SetMusicDuck(float multiplier)
        {
            _musicDuck = Mathf.Clamp01(multiplier);
            ApplyVolumes();
        }

        public void PlayMusic(MusicId id) => PlayMusic(id, defaultMusicFade);

        public void PlayMusic(MusicId id, float fadeSeconds)
        {
            if (_musicSources == null) return;
            if (id == _currentMusic && _musicSources[_activeMusic].isPlaying) return;

            var entry = id == MusicId.None || library == null ? null : library.GetMusic(id);
            _currentMusic = entry != null ? id : MusicId.None;

            var from = _musicSources[_activeMusic];
            _activeMusic = 1 - _activeMusic;
            var to = _musicSources[_activeMusic];

            to.Stop();
            float targetBase = 0f;
            if (entry != null && entry.clip != null)
            {
                to.clip = entry.clip;
                to.loop = entry.loop;
                to.volume = 0f;
                to.Play();
                targetBase = entry.volume;
            }

            EventSink?.Invoke("music," + (entry != null && entry.clip != null ? entry.clip.name : "none") + "," +
                              F(targetBase * MusicVolumeSetting * _musicDuck) + "," + (entry != null && entry.loop) + "," + F(fadeSeconds));

            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(CrossFade(from, to, targetBase, fadeSeconds));
        }

        public void StopMusic(float fadeSeconds = 0.5f) => PlayMusic(MusicId.None, fadeSeconds);

        private IEnumerator CrossFade(AudioSource from, AudioSource to, float targetBase, float duration)
        {
            float startFrom = from.volume;
            float t = 0f;
            _currentMusicBaseVolume = targetBase;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / Mathf.Max(0.0001f, duration));
                from.volume = Mathf.Lerp(startFrom, 0f, k);
                to.volume = Mathf.Lerp(0f, targetBase * MusicVolumeSetting * _musicDuck, k);
                yield return null;
            }
            from.Stop();
            from.volume = 0f;
            to.volume = targetBase * MusicVolumeSetting * _musicDuck;
            _fadeRoutine = null;
        }

        public void PlaySfx(SoundId id, float volumeScale = 1f)
        {
            SfxPlayCount++;
            LastSound = id;
            if (_sfxSources == null || library == null) return;

            var entry = library.GetSound(id);
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return;

            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out float last) && now - last < entry.cooldown) return;
            _lastPlayed[id] = now;

            var clip = entry.clips[Random.Range(0, entry.clips.Length)];
            if (clip == null) return;

            var src = _sfxSources[_nextSfx];
            _nextSfx = (_nextSfx + 1) % _sfxSources.Length;
            src.pitch = entry.pitchVariance > 0f ? 1f + Random.Range(-entry.pitchVariance, entry.pitchVariance) : 1f;
            float volume = Mathf.Clamp(entry.volume * volumeScale * SfxVolumeSetting, 0f, 1.5f);
            src.PlayOneShot(clip, volume);
            EventSink?.Invoke("sfx," + clip.name + "," + F(volume) + "," + F(src.pitch) + ",");
        }

        /// <summary>Applies the current settings to the music right now (used after a slider change).</summary>
        public void RefreshVolumes() => ApplyVolumes();
    }
}
