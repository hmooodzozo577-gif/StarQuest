using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarQuest.Audio
{
    /// <summary>
    /// Maps sound and music identifiers to audio clips. Replacing the placeholder audio with
    /// final assets only requires assigning new clips in this asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Star Quest/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Serializable]
        public class SoundEntry
        {
            public SoundId id;
            public AudioClip[] clips;
            [Range(0f, 1.5f)] public float volume = 1f;
            [Range(0f, 0.5f)] public float pitchVariance = 0f;
            [Tooltip("Minimum seconds between two plays of this sound (prevents stacking).")]
            [Min(0f)] public float cooldown = 0.03f;
        }

        [Serializable]
        public class MusicEntry
        {
            public MusicId id;
            public AudioClip clip;
            [Range(0f, 1.5f)] public float volume = 1f;
            public bool loop = true;
        }

        public List<SoundEntry> sounds = new List<SoundEntry>();
        public List<MusicEntry> music = new List<MusicEntry>();

        private Dictionary<SoundId, SoundEntry> _soundLookup;
        private Dictionary<MusicId, MusicEntry> _musicLookup;

        public SoundEntry GetSound(SoundId id)
        {
            if (_soundLookup == null)
            {
                _soundLookup = new Dictionary<SoundId, SoundEntry>();
                foreach (var s in sounds) if (s != null) _soundLookup[s.id] = s;
            }
            return _soundLookup.TryGetValue(id, out var entry) ? entry : null;
        }

        public MusicEntry GetMusic(MusicId id)
        {
            if (_musicLookup == null)
            {
                _musicLookup = new Dictionary<MusicId, MusicEntry>();
                foreach (var m in music) if (m != null) _musicLookup[m.id] = m;
            }
            return _musicLookup.TryGetValue(id, out var entry) ? entry : null;
        }

        private void OnValidate()
        {
            _soundLookup = null;
            _musicLookup = null;
        }
    }
}
